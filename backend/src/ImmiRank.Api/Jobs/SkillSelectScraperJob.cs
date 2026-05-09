using ImmiRank.Api.Services;
using ImmiRank.Data;
using ImmiRank.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;

namespace ImmiRank.Api.Jobs;

public class SkillSelectScraperJob(
    AppDbContext db,
    OccupationSearchService occupationSearch,
    ILogger<SkillSelectScraperJob> logger)
{
    private const string QlikUrl =
        "https://api.dynamic.reports.employment.gov.au/anonap/extensions/" +
        "hSKLS02_SkillSelect_EOI_Data/hSKLS02_SkillSelect_EOI_Data.html";

    // Visa types we care about — filter on the Parameters page
    private static readonly string[] TargetVisaTypes =
        ["189PTS", "190SAS", "491FSR", "491SNR"];

    public async Task RunAsync()
    {
        logger.LogInformation("SkillSelect scrape started");

        var downloadPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.csv");
        try
        {
            await DownloadCsvAsync(downloadPath);
            await IngestAsync(downloadPath);
            logger.LogInformation("SkillSelect scrape completed successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SkillSelect scrape failed — manual re-trigger required");
            throw; // re-throw so Hangfire marks the job as failed
        }
        finally
        {
            if (File.Exists(downloadPath)) File.Delete(downloadPath);
        }
    }

    private async Task DownloadCsvAsync(string savePath)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new()
        {
            Headless = true
        });

        var context = await browser.NewContextAsync(new()
        {
            AcceptDownloads = true,
            ViewportSize = new() { Width = 1920, Height = 1080 }
        });

        var page = await context.NewPageAsync();

        // ─── Sheet 1: Dashboard Overview ───
        logger.LogInformation("Navigating to Qlik dashboard");
        await page.GotoAsync(QlikUrl, new() { WaitUntil = WaitUntilState.NetworkIdle, Timeout = 60000 });
        await page.WaitForTimeoutAsync(5000); // Qlik needs time to render

        // ─── Sheet 2: EOI Parameters ───
        logger.LogInformation("Navigating to EOI Parameters sheet");
        await page.Locator("a:has-text('Next')").ClickAsync();
        await page.WaitForTimeoutAsync(3000);

        // Step 2: Select visa types in filter pane
        // The filter pane has a dropdown — we need to select our target visa types
        logger.LogInformation("Setting visa type filters");
        var filterPane = page.Locator(".qv-filterpane, [class*='filter-pane']").First;
        if (await filterPane.CountAsync() > 0)
        {
            await filterPane.ClickAsync();
            await page.WaitForTimeoutAsync(1000);

            // Try to select our target visa types
            foreach (var visaType in TargetVisaTypes)
            {
                var option = page.Locator($"[data-value*='{visaType}'], .qv-listbox-text:has-text('{visaType}')").First;
                if (await option.CountAsync() > 0)
                {
                    await option.ClickAsync();
                    await page.WaitForTimeoutAsync(500);
                }
            }
        }

        // Step 3: Toggle additional columns — Occupations and Points
        logger.LogInformation("Toggling Occupations and Points columns");
        await ToggleColumnYes(page, "Occupations");
        await ToggleColumnYes(page, "Points");

        // ─── Sheet 3: Results Table ───
        logger.LogInformation("Navigating to Results Table sheet");
        await page.Locator("a:has-text('Next')").ClickAsync();
        await page.WaitForTimeoutAsync(5000); // table needs time to load

        // Wait for the table to have actual data rows
        await page.WaitForSelectorAsync("table tbody tr, .qv-st-data-cell", new() { Timeout = 30000 });
        await page.WaitForTimeoutAsync(2000);

        // ─── Export: Right-click table → "Export data" ───
        logger.LogInformation("Exporting data via right-click context menu");
        var table = page.Locator("table, .qv-st-container, [class*='straight-table']").First;
        await table.ClickAsync(new() { Button = MouseButton.Right });
        await page.WaitForTimeoutAsync(1000);

        // Click "Export data" in the context menu
        var download = await page.RunAndWaitForDownloadAsync(async () =>
        {
            var exportItem = page.Locator("text='Export data'").First;
            if (await exportItem.CountAsync() == 0)
            {
                // Fallback: try other export menu text variations
                exportItem = page.Locator("[class*='menu'] :text('Export'), [class*='menu'] :text('export')").First;
            }
            await exportItem.ClickAsync();
        }, new() { Timeout = 30000 });

        await download.SaveAsAsync(savePath);
        logger.LogInformation("CSV downloaded to {Path}", savePath);
    }

    private static async Task ToggleColumnYes(IPage page, string columnName)
    {
        // Find the column toggle section by its header text, then click "Yes"
        // Structure: a container with the column name text, containing Yes/No buttons
        var section = page.Locator($":has-text('{columnName}')").Filter(
            new() { Has = page.Locator("text='Yes'") });

        var yesButton = section.Locator("text='Yes'").First;
        if (await yesButton.CountAsync() > 0)
        {
            await yesButton.ClickAsync();
            await page.WaitForTimeoutAsync(500);
        }
    }

    private async Task IngestAsync(string csvPath)
    {
        var rows = CsvParser.Parse(csvPath);
        if (rows.Count == 0)
            throw new InvalidOperationException("Parsed CSV had no data rows — aborting ingest");

        var releaseDate = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(-(DateTime.UtcNow.Day - 1)));
        var label = releaseDate.ToString("MMMM yyyy");

        var round = await db.EoiRounds.FirstOrDefaultAsync(r => r.ReleaseDate == releaseDate)
            ?? db.EoiRounds.Add(new EoiRound
            {
                ReleaseDate = releaseDate,
                Label = label,
                ScrapedAt = DateTimeOffset.UtcNow
            }).Entity;

        await db.SaveChangesAsync();

        // Load all existing snapshots for this round in one query
        var existingSnapshots = await db.PoolSnapshots
            .Where(s => s.RoundId == round.Id)
            .ToListAsync();
        var existingIndex = existingSnapshots.ToDictionary(
            s => (s.VisaType, s.AnzscoCode, s.ScoreBand, s.State));

        foreach (var row in rows)
        {
            if (existingIndex.TryGetValue((row.VisaType, row.AnzscoCode, row.ScoreBand, row.State), out var snap))
                snap.EoiCount = row.EoiCount;
            else
                db.PoolSnapshots.Add(new PoolSnapshot
                {
                    RoundId = round.Id,
                    VisaType = row.VisaType,
                    AnzscoCode = row.AnzscoCode,
                    State = row.State,
                    ScoreBand = row.ScoreBand,
                    EoiCount = row.EoiCount
                });
        }

        await db.SaveChangesAsync();

        // Refresh Elasticsearch from occupations table
        var occupations = await db.Occupations.ToListAsync();
        if (occupations.Count > 0)
            await occupationSearch.IndexOccupationsAsync(occupations);

        logger.LogInformation("Ingested {Count} rows for round {Label}", rows.Count, label);
    }
}
