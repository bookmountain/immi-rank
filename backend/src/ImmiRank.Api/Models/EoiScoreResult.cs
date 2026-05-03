// backend/src/ImmiRank.Api/Models/EoiScoreResult.cs
namespace ImmiRank.Api.Models;

public record EoiScoreBreakdown(
    int Age,
    int English,
    int Education,
    int SpecialistEducation,
    int AustralianStudy,
    int ProfessionalYear,
    int NaatiCcl,
    int WorkExperience,
    int Partner
);

public record EoiScoreResult(
    int TotalScore,
    EoiScoreBreakdown Breakdown,
    string? AgeWarning
);
