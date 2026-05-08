using System.Text.Json;
using ImmiRank.Api.Models;
using ImmiRank.Data;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace ImmiRank.Api.Services;

public class PoolCacheService(IConnectionMultiplexer redis, AppDbContext db)
{
    private readonly IDatabase _cache = redis.GetDatabase();
    private static readonly TimeSpan Ttl = TimeSpan.FromHours(24);

    public async Task<IList<ScoreBandData>> GetBandsAsync(
        string visaType, string anzscoCode, string? state)
    {
        var key = CacheKey(visaType, anzscoCode, state);
        var cached = await _cache.StringGetAsync(key);
        if (cached.HasValue)
            return JsonSerializer.Deserialize<List<ScoreBandData>>(cached!)!;

        var latestRoundId = await GetLatestRoundIdAsync();
        if (latestRoundId == null) return Array.Empty<ScoreBandData>();

        var bands = await db.PoolSnapshots
            .Where(s => s.RoundId == latestRoundId
                     && s.VisaType == visaType
                     && s.AnzscoCode == anzscoCode
                     && s.State == state)
            .OrderBy(s => s.ScoreBand)
            .Select(s => new ScoreBandData(s.ScoreBand, s.EoiCount))
            .ToListAsync();

        await _cache.StringSetAsync(key, JsonSerializer.Serialize(bands), Ttl);
        return bands;
    }

    public async Task InvalidateAsync(string visaType, string anzscoCode, string? state)
    {
        var key = CacheKey(visaType, anzscoCode, state);
        await _cache.KeyDeleteAsync(key);
        await _cache.KeyDeleteAsync("latest_round_id");
    }

    private async Task<Guid?> GetLatestRoundIdAsync()
    {
        var cached = await _cache.StringGetAsync("latest_round_id");
        if (cached.HasValue && Guid.TryParse(cached, out var id)) return id;

        var latest = await db.EoiRounds
            .OrderByDescending(r => r.ReleaseDate)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync();

        if (latest.HasValue)
            await _cache.StringSetAsync("latest_round_id", latest.ToString(), TimeSpan.FromHours(1));

        return latest;
    }

    private static string CacheKey(string visa, string anzsco, string? state)
        => $"pool:{visa}:{anzsco}:{state ?? "null"}";
}
