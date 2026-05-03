// backend/src/ImmiRank.Api/Services/EoiScoreCalculator.cs
using ImmiRank.Api.Models;

namespace ImmiRank.Api.Services;

public class EoiScoreCalculator
{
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
}
