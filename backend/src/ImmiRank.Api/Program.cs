using Elastic.Clients.Elasticsearch;
using Elastic.Transport;
using Hangfire;
using Hangfire.PostgreSql;
using ImmiRank.Api.Hubs;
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

// Hangfire
// Note: Hangfire.PostgreSql 1.21.1 doesn't expose connection string in the lambda overload.
// Using the deprecated string overload for now with Postgres connection string.
builder.Services.AddHangfire(hf =>
    hf.UsePostgreSqlStorage(cfg.GetConnectionString("Postgres")));
builder.Services.AddHangfireServer();

// SignalR
builder.Services.AddSignalR();

builder.Services.AddControllers();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:5173")
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials()));

var app = builder.Build();

app.UseCors();
app.MapControllers();
app.MapHub<EoiScoreHub>("/hubs/eoi-score");
app.UseHangfireDashboard("/hangfire");

app.Run();
