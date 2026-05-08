using ImmiRank.Api.Models;

namespace ImmiRank.Api.Services;

public class PoolRankingService
{
    public PoolRankResult Rank(
        int userScore,
        IList<ScoreBandData> bands,
        int? lastCutoff,
        int? lastInvitations,
        DateOnly? lastRoundDate)
    {
        var above  = bands.Where(b => b.ScoreBand > userScore).Sum(b => b.EoiCount);
        var atBand = bands.Where(b => b.ScoreBand == userScore).Sum(b => b.EoiCount);
        var below  = bands.Where(b => b.ScoreBand < userScore).Sum(b => b.EoiCount);
        var total  = above + atBand + below;

        var percentile = total > 0 ? Math.Round((above / (double)total) * 100, 1) : 0.0;

        return new PoolRankResult(
            above, atBand, below, total, percentile,
            lastCutoff, lastInvitations, lastRoundDate,
            lastCutoff.HasValue && userScore >= lastCutoff.Value,
            bands.ToList().AsReadOnly()
        );
    }
}
