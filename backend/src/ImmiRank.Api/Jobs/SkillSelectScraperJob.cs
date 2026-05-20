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

    public async Task RunAsync()
    {
        logger.LogInformation("SkillSelect scrape started");

        var downloadPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.xlsx");
        try
        {
            await DownloadExcelAsync(downloadPath);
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

    private async Task DownloadExcelAsync(string savePath)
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
        await page.WaitForTimeoutAsync(8000); // Qlik needs time to render

        // ─── Get the iframe — all Qlik content is inside iframe#f1 ───
        var frame = page.Frame("f1")
            ?? page.Frames.FirstOrDefault(f => f.Url.Contains("single"))
            ?? throw new InvalidOperationException("Could not find Qlik iframe (f1)");
        logger.LogInformation("Found Qlik iframe: {Url}", frame.Url[..Math.Min(frame.Url.Length, 100)]);

        // ─── Sheet 2: EOI Parameters ───
        logger.LogInformation("Navigating to EOI Parameters sheet");
        await page.Locator("a:has-text('Next')").ClickAsync();
        await page.WaitForTimeoutAsync(5000);

        // Toggle additional columns to "Yes" inside the iframe
        // Each toggle has a parent qv-object with a title (e.g. "Occupations", "Points")
        // containing Yes/No lui-buttons. "No" is active by default.
        // Only 2 additional columns can be toggled at a time on this dashboard.
        await ToggleColumnInFrame(frame, "Occupations");
        await ToggleColumnInFrame(frame, "Points");

        // ─── Sheet 3: Results Table ───
        logger.LogInformation("Navigating to Results Table sheet");
        await page.Locator("a:has-text('Next')").ClickAsync();
        await page.WaitForTimeoutAsync(5000);

        // Wait for the table data to render inside the iframe
        logger.LogInformation("Waiting for table data to render in iframe");
        await frame.WaitForSelectorAsync(".qv-st-data-cell", new() { Timeout = 60000 });
        await page.WaitForTimeoutAsync(2000);

        // ─── Export: Right-click table → "Export data" → two-step dialog ───
        logger.LogInformation("Exporting data via right-click context menu");
        var table = frame.Locator(".qv-st-data").First;
        await table.ClickAsync(new() { Button = MouseButton.Right });
        await page.WaitForTimeoutAsync(1500);

        // Step 1: Click "Export data" in the right-click context menu (inside iframe)
        var exportItem = frame.Locator("text='Export data'").First;
        await exportItem.ClickAsync();
        logger.LogInformation("Clicked Export data, waiting for settings dialog");
        await page.WaitForTimeoutAsync(2000);

        // Step 2: Click "Export" in the "Data settings" confirmation dialog
        var exportBtn = frame.Locator(".lui-dialog__footer button:has-text('Export')").First;
        await exportBtn.ClickAsync();
        logger.LogInformation("Clicked Export in dialog, waiting for download link");

        // Step 3: Wait for the "Click here to download" dialog to appear
        await frame.WaitForSelectorAsync(".export-url", new() { Timeout = 60000 });
        logger.LogInformation("Download link appeared, clicking to download");

        // Step 4: Click the download link and catch the browser download event
        var download = await page.RunAndWaitForDownloadAsync(async () =>
        {
            await frame.Locator(".export-url").ClickAsync();
        }, new() { Timeout = 60000 });

        await download.SaveAsAsync(savePath);
        logger.LogInformation("Excel downloaded to {Path}", savePath);
    }

    private async Task ToggleColumnInFrame(IFrame frame, string columnTitle)
    {
        // Each toggle lives inside a qv-object container whose .qv-object-title-text
        // has the column name (e.g. "Occupations", "Points"). Inside that container
        // there are Yes/No lui-buttons. We find the right Yes button by matching
        // the parent container's title.
        logger.LogInformation("Toggling column: {Column}", columnTitle);

        var allYesButtons = frame.Locator("button.lui-button:has-text('Yes')");
        var count = await allYesButtons.CountAsync();

        for (var i = 0; i < count; i++)
        {
            var btn = allYesButtons.Nth(i);

            // Walk up the DOM to find the parent qv-object title
            var parentTitle = await btn.EvaluateAsync<string>("""
                el => {
                    let parent = el.parentElement;
                    for (let j = 0; j < 15; j++) {
                        if (!parent) break;
                        const title = parent.querySelector('.qv-object-title-text');
                        if (title) return title.textContent?.trim() || '';
                        parent = parent.parentElement;
                    }
                    return '';
                }
            """);

            if (!parentTitle.Equals(columnTitle, StringComparison.OrdinalIgnoreCase))
                continue;

            var classes = await btn.GetAttributeAsync("class") ?? "";
            if (classes.Contains("lui-active"))
            {
                logger.LogInformation("{Column} already set to Yes", columnTitle);
                return;
            }

            await btn.ClickAsync();
            await frame.WaitForTimeoutAsync(2000);
            logger.LogInformation("Toggled {Column} to Yes", columnTitle);
            return;
        }

        logger.LogWarning("Could not find toggle for column: {Column} (searched {Count} buttons)", columnTitle, count);
    }

    private async Task IngestAsync(string excelPath)
    {
        var rows = PoolSnapshotRows.Consolidate(ExcelParser.Parse(excelPath));
        if (rows.Count == 0)
            throw new InvalidOperationException("Parsed Excel had no data rows — aborting ingest");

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
        var existingGroups = existingSnapshots
            .GroupBy(s => (s.VisaType, s.AnzscoCode, s.State, s.ScoreBand))
            .ToList();
        var existingIndex = existingGroups.ToDictionary(g => g.Key, g => g.First());

        var duplicateSnapshots = existingGroups
            .SelectMany(g => g.Skip(1))
            .ToList();
        db.PoolSnapshots.RemoveRange(duplicateSnapshots);

        foreach (var row in rows)
        {
            if (existingIndex.TryGetValue((row.VisaType, row.AnzscoCode, row.State, row.ScoreBand), out var snap))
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
