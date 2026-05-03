// backend/tests/ImmiRank.Tests/EoiScoreCalculatorTests.cs
using FluentAssertions;
using ImmiRank.Api.Models;
using ImmiRank.Api.Services;

namespace ImmiRank.Tests;

public class EoiScoreCalculatorTests
{
    private readonly EoiScoreCalculator _calc = new();

    // --- English level ---

    [Theory]
    [InlineData(79, 79, 79, 79, EnglishLevel.Superior)]
    [InlineData(85, 90, 80, 79, EnglishLevel.Superior)]
    [InlineData(65, 65, 65, 65, EnglishLevel.Proficient)]
    [InlineData(79, 79, 79, 65, EnglishLevel.Proficient)]   // minimum at Proficient threshold
    [InlineData(79, 79, 79, 64, EnglishLevel.Competent)]    // just below Proficient threshold
    [InlineData(50, 50, 50, 50, EnglishLevel.Competent)]
    [InlineData(49, 79, 79, 79, EnglishLevel.BelowCompetent)]
    public void DetermineEnglishLevel_Pte(decimal l, decimal r, decimal s, decimal w, EnglishLevel expected)
    {
        var test = new EnglishTestInput(EnglishTestType.PTE, l, r, s, w);
        EoiScoreCalculator.DetermineEnglishLevel(test).Should().Be(expected);
    }

    [Theory]
    [InlineData(8, 8, 8, 8, EnglishLevel.Superior)]
    [InlineData(7, 7, 7, 7, EnglishLevel.Proficient)]
    [InlineData(8, 8, 8, 7, EnglishLevel.Proficient)]   // one band below Superior
    [InlineData(6, 6, 6, 6, EnglishLevel.Competent)]
    [InlineData(5, 8, 8, 8, EnglishLevel.BelowCompetent)]
    public void DetermineEnglishLevel_Ielts(decimal l, decimal r, decimal s, decimal w, EnglishLevel expected)
    {
        var test = new EnglishTestInput(EnglishTestType.IELTS, l, r, s, w);
        EoiScoreCalculator.DetermineEnglishLevel(test).Should().Be(expected);
    }

    [Theory]
    [InlineData(EnglishLevel.Superior, 20)]
    [InlineData(EnglishLevel.Proficient, 10)]
    [InlineData(EnglishLevel.Competent, 0)]
    [InlineData(EnglishLevel.BelowCompetent, 0)]
    public void EnglishPoints_ReturnsCorrectPoints(EnglishLevel level, int expected)
    {
        EoiScoreCalculator.EnglishPoints(level).Should().Be(expected);
    }
}
