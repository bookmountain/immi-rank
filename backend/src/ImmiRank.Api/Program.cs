using Elastic.Clients.Elasticsearch;
using Elastic.Transport;
using Hangfire;
using Hangfire.PostgreSql;
using ImmiRank.Api;
using ImmiRank.Api.Hubs;
using ImmiRank.Api.Jobs;
using ImmiRank.Api.Services;
using ImmiRank.Data;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// Database
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(cfg.GetConnectionString("Postgres"))
       .UseSnakeCaseNamingConvention());

// Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(cfg.GetConnectionString("Redis")!));

// Elasticsearch
builder.Services.AddSingleton(_ =>
    new ElasticsearchClient(new ElasticsearchClientSettings(
        new Uri(cfg["Elasticsearch:Url"]!))));
builder.Services.AddScoped<OccupationSearchService>();

// Services
builder.Services.AddScoped<EoiScoreCalculator>();
builder.Services.AddScoped<PoolRankingService>();
builder.Services.AddScoped<PoolCacheService>();
builder.Services.AddScoped<SkillSelectScraperJob>();

// Hangfire
// Note: Hangfire.PostgreSql 1.21.1 doesn't expose connection string in the lambda overload.
// Using the deprecated string overload for now with Postgres connection string.
builder.Services.AddHangfire(hf =>
    hf.UsePostgreSqlStorage(cfg.GetConnectionString("Postgres")));
builder.Services.AddHangfireServer();

// SignalR
builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.SetIsOriginAllowed(origin => new Uri(origin).Host == "localhost")
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials()));

var app = builder.Build();

app.UseCors();
app.MapControllers();
app.MapHub<EoiScoreHub>("/hubs/eoi-score");
app.UseHangfireDashboard("/hangfire");

app.Services.GetRequiredService<IRecurringJobManager>()
    .AddOrUpdate<SkillSelectScraperJob>(
        "skillselect-monthly-scrape",
        job => job.RunAsync(),
        Cron.Monthly(1)); // 1st of each month

// Admin endpoint to manually trigger scrape
app.MapPost("/admin/scrape", (IBackgroundJobClient jobs) =>
{
    var jobId = jobs.Enqueue<SkillSelectScraperJob>(j => j.RunAsync());
    return Results.Ok(new { jobId });
});

// Seed ANZSCO occupations + index into Elasticsearch
app.MapPost("/admin/seed-occupations", async (AppDbContext db, OccupationSearchService search) =>
{
    var occupations = SeedData.GetOccupations();
    foreach (var occ in occupations)
    {
        var existing = await db.Occupations.FindAsync(occ.Code);
        if (existing is null)
            db.Occupations.Add(occ);
        else
        {
            existing.Title = occ.Title;
            existing.SkillLevel = occ.SkillLevel;
            existing.OnMltssl = occ.OnMltssl;
            existing.OnStsol = occ.OnStsol;
        }
    }
    await db.SaveChangesAsync();

    var all = await db.Occupations.ToListAsync();
    await search.IndexOccupationsAsync(all);

    return Results.Ok(new { seeded = all.Count });
});

// Seed sample pool data for development (realistic score band distributions)
app.MapPost("/admin/seed-pool", async (AppDbContext db) =>
{
    var releaseDate = DateOnly.FromDateTime(DateTime.UtcNow);
    var existing = await db.EoiRounds.FirstOrDefaultAsync(r => r.ReleaseDate == releaseDate);
    if (existing is not null)
        return Results.Ok(new { message = "Pool data already seeded for today" });

    var round = db.EoiRounds.Add(new ImmiRank.Data.Entities.EoiRound
    {
        ReleaseDate = releaseDate,
        Label = releaseDate.ToString("MMMM yyyy"),
        ScrapedAt = DateTimeOffset.UtcNow
    }).Entity;
    await db.SaveChangesAsync();

    // Seed realistic pool distributions for all occupations in the DB
    var occupations = await db.Occupations.ToListAsync();
    var rng = new Random(42);

    foreach (var occ in occupations)
    {
        var visaTypes = new List<string> { "189" };
        if (occ.OnStsol || occ.OnMltssl) { visaTypes.Add("190"); visaTypes.Add("491"); }

        foreach (var visa in visaTypes)
        {
            var states = visa == "189"
                ? new string?[] { null }
                : new string?[] { "NSW", "VIC", "QLD", "SA", "WA" };

            foreach (var state in states)
            {
                // Realistic bell-curve-ish distribution peaking around 70-80
                var bandCounts = new (int band, int baseCount)[]
                {
                    (65, rng.Next(80, 300)),
                    (70, rng.Next(200, 600)),
                    (75, rng.Next(150, 500)),
                    (80, rng.Next(100, 350)),
                    (85, rng.Next(50, 200)),
                    (90, rng.Next(20, 100)),
                    (95, rng.Next(5, 40)),
                    (100, rng.Next(1, 15)),
                };

                foreach (var (band, count) in bandCounts)
                {
                    db.PoolSnapshots.Add(new ImmiRank.Data.Entities.PoolSnapshot
                    {
                        RoundId = round.Id,
                        VisaType = visa,
                        AnzscoCode = occ.Code,
                        State = state,
                        ScoreBand = band,
                        EoiCount = count
                    });
                }
            }
        }
    }

    await db.SaveChangesAsync();

    // Add invitation round data for all occupations
    foreach (var occ in occupations)
    {
        if (occ.OnMltssl)
        {
            db.InvitationRounds.Add(new ImmiRank.Data.Entities.InvitationRound
            {
                RoundId = round.Id,
                VisaType = "189",
                AnzscoCode = occ.Code,
                State = null,
                CutoffScore = rng.Next(75, 90),
                InvitationsIssued = rng.Next(50, 300)
            });
        }
    }

    await db.SaveChangesAsync();

    // Clear Redis pool cache so fresh data is served
    var redis = app.Services.GetRequiredService<IConnectionMultiplexer>();
    var cacheDb = redis.GetDatabase();
    await cacheDb.KeyDeleteAsync("latest_round_id");

    return Results.Ok(new { message = "Pool data seeded", occupations = occupations.Count });
});

app.Run();
