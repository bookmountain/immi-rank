using FluentAssertions;
using ImmiRank.Api.Models;
using ImmiRank.Api.Services;

namespace ImmiRank.Tests;

public class PoolRankingServiceTests
{
    private readonly PoolRankingService _svc = new();

    private static readonly List<ScoreBandData> SampleBands = new()
    {
        new(65, 500),
        new(70, 400),
        new(75, 300),
        new(80, 200),
        new(85, 100),  // user's band
        new(90, 50),
        new(95, 30),
    };

    [Fact]
    public void Rank_CountsEoisCorrectly()
    {
        var result = _svc.Rank(85, SampleBands, lastCutoff: null, lastInvitations: null, lastRoundDate: null);

        result.EoisAbove.Should().Be(80);   // 50 + 30
        result.EoisAtBand.Should().Be(100);
        result.EoisBelow.Should().Be(1400); // 500+400+300+200
        result.TotalPool.Should().Be(1580);
    }

    [Fact]
    public void Rank_PercentileFromTop_IsCorrect()
    {
        var result = _svc.Rank(85, SampleBands, null, null, null);
        // 80 / 1580 * 100 = 5.06...
        result.PercentileFromTop.Should().BeApproximately(5.1, 0.1);
    }

    [Fact]
    public void Rank_WouldHaveBeenInvited_TrueWhenScoreMeetsCutoff()
    {
        var result = _svc.Rank(85, SampleBands, lastCutoff: 85, lastInvitations: 50,
            lastRoundDate: new DateOnly(2026, 4, 1));

        result.WouldHaveBeenInvited.Should().BeTrue();
        result.LastCutoffScore.Should().Be(85);
    }

    [Fact]
    public void Rank_WouldHaveBeenInvited_FalseWhenScoreBelowCutoff()
    {
        var result = _svc.Rank(80, SampleBands, lastCutoff: 85, lastInvitations: 50,
            lastRoundDate: new DateOnly(2026, 4, 1));

        result.WouldHaveBeenInvited.Should().BeFalse();
    }

    [Fact]
    public void Rank_EmptyPool_ReturnsZeroPercentile()
    {
        var result = _svc.Rank(85, new List<ScoreBandData>(), null, null, null);
        result.PercentileFromTop.Should().Be(0);
        result.TotalPool.Should().Be(0);
    }
}
