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
        {
            var cachedBands = JsonSerializer.Deserialize<List<ScoreBandData>>(cached!)!;
            if (cachedBands.Count > 0 || state is null)
                return cachedBands;
        }

        var latestRoundId = await GetLatestRoundIdAsync();
        if (latestRoundId == null) return Array.Empty<ScoreBandData>();

        var bands = await LoadBandsAsync(latestRoundId.Value, visaType, anzscoCode, state);

        await _cache.StringSetAsync(key, JsonSerializer.Serialize(bands), Ttl);
        return bands;
    }

    private Task<List<ScoreBandData>> LoadBandsAsync(
        Guid roundId,
        string visaType,
        string anzscoCode,
        string? state)
    {
        return db.PoolSnapshots
            .Where(s => s.RoundId == roundId
                     && s.VisaType == visaType
                     && s.AnzscoCode == anzscoCode
                     && s.State == state)
            .GroupBy(s => s.ScoreBand)
            .OrderBy(g => g.Key)
            .Select(g => new ScoreBandData(g.Key, g.Sum(s => s.EoiCount)))
            .ToListAsync();
    }

    public async Task InvalidateAsync(string visaType, string anzscoCode, string? state)
    {
        var key = CacheKey(visaType, anzscoCode, state);
        await _cache.KeyDeleteAsync(key);
        await _cache.KeyDeleteAsync("latest_round_id");
    }

    public async Task<Guid?> GetLatestRoundIdAsync()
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
        => $"pool:v2:{visa}:{anzsco}:{state ?? "null"}";
}
