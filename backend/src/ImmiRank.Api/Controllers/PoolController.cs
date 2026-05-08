using ImmiRank.Api.Models;
using ImmiRank.Api.Services;
using ImmiRank.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ImmiRank.Api.Controllers;

[ApiController]
[Route("api/pool")]
public class PoolController(
    PoolCacheService cache,
    PoolRankingService ranker,
    AppDbContext db) : ControllerBase
{
    [HttpGet("{visaType}/{anzscoCode}")]
    public async Task<IActionResult> GetPoolRank(
        string visaType, string anzscoCode,
        [FromQuery] int? userScore,
        [FromQuery] string? state = null)
    {
        if (userScore is null)
            return BadRequest(new { error = "userScore query parameter is required" });

        var bands = await cache.GetBandsAsync(visaType, anzscoCode, state);

        // Use the same round ID the cache service used — avoids stale-round mismatch
        var latestRoundId = await cache.GetLatestRoundIdAsync();

        int? cutoff = null;
        int? invitations = null;
        DateOnly? roundDate = null;

        if (latestRoundId.HasValue)
        {
            var invite = await db.InvitationRounds
                .Where(r => r.RoundId == latestRoundId.Value
                         && r.VisaType == visaType
                         && r.AnzscoCode == anzscoCode
                         && r.State == state)
                .FirstOrDefaultAsync();

            var round = await db.EoiRounds.FindAsync(latestRoundId.Value);

            cutoff      = invite?.CutoffScore;
            invitations = invite?.InvitationsIssued;
            roundDate   = round?.ReleaseDate;
        }

        var result = ranker.Rank(userScore.Value, bands, cutoff, invitations, roundDate);
        return Ok(result);
    }
}
