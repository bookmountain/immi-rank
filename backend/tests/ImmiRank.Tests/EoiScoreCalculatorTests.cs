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

    // --- Age ---

    [Theory]
    [InlineData(18, 25)]
    [InlineData(24, 25)]
    [InlineData(25, 30)]
    [InlineData(32, 30)]
    [InlineData(33, 25)]
    [InlineData(39, 25)]
    [InlineData(40, 15)]
    [InlineData(44, 15)]
    [InlineData(45, 0)]
    [InlineData(60, 0)]
    public void AgePoints_ReturnsCorrectBand(int age, int expected)
    {
        EoiScoreCalculator.AgePoints(age).Should().Be(expected);
    }

    // --- Work experience cap ---

    [Theory]
    [InlineData(OverseasWorkYears.EightPlus, AustralianWorkYears.EightPlus, 20)]      // cap at 20
    [InlineData(OverseasWorkYears.FiveToSeven, AustralianWorkYears.FiveToSeven, 20)]  // 10+15=25 → capped
    [InlineData(OverseasWorkYears.ThreeToFour, AustralianWorkYears.OneToTwo, 10)]     // 5+5=10
    [InlineData(OverseasWorkYears.None, AustralianWorkYears.None, 0)]
    [InlineData(OverseasWorkYears.EightPlus, AustralianWorkYears.None, 15)]
    [InlineData(OverseasWorkYears.None, AustralianWorkYears.EightPlus, 20)]
    public void WorkExperiencePoints_RespectsCap(
        OverseasWorkYears overseas, AustralianWorkYears au, int expected)
    {
        EoiScoreCalculator.WorkExperiencePoints(overseas, au).Should().Be(expected);
    }

    // --- Partner ---

    [Fact]
    public void PartnerPoints_Single_Returns10()
    {
        EoiScoreCalculator.PartnerPoints(PartnerStatus.Single, null).Should().Be(10);
    }

    [Fact]
    public void PartnerPoints_PartnerIsAuPr_Returns10()
    {
        EoiScoreCalculator.PartnerPoints(PartnerStatus.PartnerIsAuNzPrCitizen, null)
            .Should().Be(10);
    }

    [Fact]
    public void PartnerPoints_HasPartnerCompetentEnglishAndSkills_Returns10()
    {
        var details = new PartnerDetails(
            new EnglishTestInput(EnglishTestType.PTE, 50, 50, 50, 50),
            HasSkillsAssessment: true);
        EoiScoreCalculator.PartnerPoints(PartnerStatus.HasPartner, details).Should().Be(10);
    }

    [Fact]
    public void PartnerPoints_HasPartnerCompetentEnglishOnly_Returns5()
    {
        var details = new PartnerDetails(
            new EnglishTestInput(EnglishTestType.PTE, 50, 50, 50, 50),
            HasSkillsAssessment: false);
        EoiScoreCalculator.PartnerPoints(PartnerStatus.HasPartner, details).Should().Be(5);
    }

    [Fact]
    public void PartnerPoints_HasPartnerBelowCompetent_Returns0()
    {
        var details = new PartnerDetails(
            new EnglishTestInput(EnglishTestType.PTE, 40, 40, 40, 40),
            HasSkillsAssessment: true);
        EoiScoreCalculator.PartnerPoints(PartnerStatus.HasPartner, details).Should().Be(0);
    }

    [Fact]
    public void PartnerPoints_HasPartnerNullDetails_Returns0()
    {
        EoiScoreCalculator.PartnerPoints(PartnerStatus.HasPartner, null).Should().Be(0);
    }

    // --- Full profile ---

    [Fact]
    public void Calculate_FullProfile_ReturnsCorrectTotal()
    {
        // Age 28 (30) + Superior PTE (20) + Master coursework (15) + AU study (5)
        // + NAATI (5) + Single (10) = 85
        var profile = new EoiProfile(
            Age: 28,
            AnzscoCode: "261313",
            English: new EnglishTestInput(EnglishTestType.PTE, 79, 79, 79, 79),
            Education: EducationLevel.BachelorOrHigher,
            HasSpecialistEducation: false,
            AustralianStudy: true,
            ProfessionalYear: false,
            NaatiCcl: true,
            OverseasWork: OverseasWorkYears.None,
            AustralianWork: AustralianWorkYears.None,
            PartnerStatus: PartnerStatus.Single,
            PartnerDetails: null,
            TargetState: "SA"
        );

        var result = new EoiScoreCalculator().Calculate(profile);

        result.TotalScore.Should().Be(85);
        result.Breakdown.Age.Should().Be(30);
        result.Breakdown.English.Should().Be(20);
        result.Breakdown.Education.Should().Be(15);
        result.Breakdown.AustralianStudy.Should().Be(5);
        result.Breakdown.NaatiCcl.Should().Be(5);
        result.Breakdown.Partner.Should().Be(10);
        result.Breakdown.WorkExperience.Should().Be(0);
    }

    [Fact]
    public void Calculate_AgeWarning_IssuedAt32()
    {
        var profile = new EoiProfile(32, "261313",
            new EnglishTestInput(EnglishTestType.PTE, 79, 79, 79, 79),
            EducationLevel.BachelorOrHigher, false, false, false, false,
            OverseasWorkYears.None, AustralianWorkYears.None,
            PartnerStatus.Single, null, null);

        var result = new EoiScoreCalculator().Calculate(profile);
        result.AgeWarning.Should().NotBeNull();
    }
}
