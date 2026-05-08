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
            AcceptDownloads = true
        });

        var page = await context.NewPageAsync();

        logger.LogInformation("Navigating to Qlik dashboard");
        await page.GotoAsync(QlikUrl, new() { WaitUntil = WaitUntilState.NetworkIdle });

        // Navigate to the data table sheet — click the "Next" button until the
        // sheet with the Excel export appears.
        // NOTE: This sequence must be verified against the live dashboard.
        // Update selector strings below after inspecting the live Qlik UI.
        await page.ClickAsync("button[aria-label='Next sheet']");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        // Click the Excel export button and wait for the download
        var download = await page.RunAndWaitForDownloadAsync(async () =>
        {
            await page.ClickAsync("button[aria-label='Download as Excel']");
        });

        await download.SaveAsAsync(savePath);
        logger.LogInformation("Excel downloaded to {Path}", savePath);
    }

    private async Task IngestAsync(string excelPath)
    {
        var rows = ExcelParser.Parse(excelPath);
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
