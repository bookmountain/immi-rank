namespace ImmiRank.Api.Models;

public record ScoreBandData(int ScoreBand, int EoiCount);

public record PoolRankResult(
    int EoisAbove,
    int EoisAtBand,
    int EoisBelow,
    int TotalPool,
    double PercentileFromTop,
    int? LastCutoffScore,
    int? LastInvitationsIssued,
    DateOnly? LastRoundDate,
    bool WouldHaveBeenInvited,
    IReadOnlyList<ScoreBandData> Bands
);
