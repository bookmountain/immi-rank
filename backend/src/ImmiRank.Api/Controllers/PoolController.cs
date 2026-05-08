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
        [FromQuery] int userScore,
        [FromQuery] string? state = null)
    {
        var bands = await cache.GetBandsAsync(visaType, anzscoCode, state);

        var latestRound = await db.EoiRounds
            .OrderByDescending(r => r.ReleaseDate)
            .FirstOrDefaultAsync();

        int? cutoff = null;
        int? invitations = null;
        DateOnly? roundDate = null;

        if (latestRound != null)
        {
            var invite = await db.InvitationRounds
                .Where(r => r.RoundId == latestRound.Id
                         && r.VisaType == visaType
                         && r.AnzscoCode == anzscoCode
                         && r.State == state)
                .FirstOrDefaultAsync();

            cutoff      = invite?.CutoffScore;
            invitations = invite?.InvitationsIssued;
            roundDate   = latestRound.ReleaseDate;
        }

        var result = ranker.Rank(userScore, bands, cutoff, invitations, roundDate);
        return Ok(result);
    }
}
