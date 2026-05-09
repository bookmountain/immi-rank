using Elastic.Clients.Elasticsearch;
using Elastic.Transport;
using Hangfire;
using Hangfire.PostgreSql;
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
    opt.UseNpgsql(cfg.GetConnectionString("Postgres")));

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

app.Run();
