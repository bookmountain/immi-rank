using ImmiRank.Api.Models;

namespace ImmiRank.Api.Services;

public class EoiScoreCalculator
{
    public EoiScoreResult Calculate(EoiProfile p)
    {
        var agePoints        = AgePoints(p.Age);
        var englishLevel     = DetermineEnglishLevel(p.English);
        var englishPoints    = EnglishPoints(englishLevel);
        var educationPoints  = EducationPoints(p.Education);
        var specialistPoints = p.HasSpecialistEducation ? 10 : 0;
        var auStudyPoints    = p.AustralianStudy ? 5 : 0;
        var pyPoints         = p.ProfessionalYear ? 5 : 0;
        var naatiPoints      = p.NaatiCcl ? 5 : 0;
        var workPoints       = WorkExperiencePoints(p.OverseasWork, p.AustralianWork);
        var partnerPoints    = PartnerPoints(p.PartnerStatus, p.PartnerDetails);

        var total = agePoints + englishPoints + educationPoints + specialistPoints
                  + auStudyPoints + pyPoints + naatiPoints + workPoints + partnerPoints;

        var ageWarning = AgeWarning(p.Age);

        return new EoiScoreResult(
            total,
            new EoiScoreBreakdown(agePoints, englishPoints, educationPoints, specialistPoints,
                auStudyPoints, pyPoints, naatiPoints, workPoints, partnerPoints),
            ageWarning
        );
    }

    public static int AgePoints(int age) => age switch
    {
        >= 18 and <= 24 => 25,
        >= 25 and <= 32 => 30,
        >= 33 and <= 39 => 25,
        >= 40 and <= 44 => 15,
        _ => 0
    };

    public static string? AgeWarning(int age) => age switch
    {
        32 => "You lose 5 pts at 33 — score drops by 5",
        39 => "You lose 10 pts at 40 — score drops by 10",
        44 => "You lose 15 pts at 45 — score drops by 15",
        _ => null
    };

    public static EnglishLevel DetermineEnglishLevel(EnglishTestInput test)
    {
        var min = Math.Min(Math.Min(test.Listening, test.Reading),
                           Math.Min(test.Speaking, test.Writing));
        return test.TestType switch
        {
            EnglishTestType.PTE when min >= 79 => EnglishLevel.Superior,
            EnglishTestType.PTE when min >= 65 => EnglishLevel.Proficient,
            EnglishTestType.PTE when min >= 50 => EnglishLevel.Competent,
            EnglishTestType.IELTS when min >= 8  => EnglishLevel.Superior,
            EnglishTestType.IELTS when min >= 7  => EnglishLevel.Proficient,
            EnglishTestType.IELTS when min >= 6  => EnglishLevel.Competent,
            _ => EnglishLevel.BelowCompetent
        };
    }

    public static int EnglishPoints(EnglishLevel level) => level switch
    {
        EnglishLevel.Superior  => 20,
        EnglishLevel.Proficient => 10,
        _ => 0
    };

    public static int EducationPoints(EducationLevel level) => level switch
    {
        EducationLevel.Doctorate        => 20,
        EducationLevel.BachelorOrHigher => 15,
        EducationLevel.DiplomaOrTrade   => 10,
        _ => 0
    };

    public static int WorkExperiencePoints(OverseasWorkYears overseas, AustralianWorkYears au)
    {
        var overseasPts = overseas switch
        {
            OverseasWorkYears.EightPlus   => 15,
            OverseasWorkYears.FiveToSeven => 10,
            OverseasWorkYears.ThreeToFour  => 5,
            _ => 0
        };
        var auPts = au switch
        {
            AustralianWorkYears.EightPlus   => 20,
            AustralianWorkYears.FiveToSeven => 15,
            AustralianWorkYears.ThreeToFour  => 10,
            AustralianWorkYears.OneToTwo     => 5,
            _ => 0
        };
        return Math.Min(overseasPts + auPts, 20);
    }

    public static int PartnerPoints(PartnerStatus status, PartnerDetails? details)
    {
        if (status is PartnerStatus.Single or PartnerStatus.PartnerIsAuNzPrCitizen)
            return 10;
        if (details?.EnglishTest is null) return 0;
        var level = DetermineEnglishLevel(details.EnglishTest);
        if (level == EnglishLevel.BelowCompetent) return 0;
        return 5 + (details.HasSkillsAssessment ? 5 : 0);
    }
}
