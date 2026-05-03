// backend/src/ImmiRank.Api/Models/EoiProfile.cs
namespace ImmiRank.Api.Models;

public enum EnglishTestType { PTE, IELTS }
public enum EnglishLevel { BelowCompetent, Competent, Proficient, Superior }
public enum EducationLevel { None, DiplomaOrTrade, BachelorOrHigher, Doctorate }
public enum OverseasWorkYears { None, LessThan3, ThreeToFour, FiveToSeven, EightPlus }
public enum AustralianWorkYears { None, LessThan1, OneToTwo, ThreeToFour, FiveToSeven, EightPlus }
public enum PartnerStatus { Single, HasPartner, PartnerIsAuNzPrCitizen }

public record EnglishTestInput(
    EnglishTestType TestType,
    decimal Listening,
    decimal Reading,
    decimal Speaking,
    decimal Writing
);

public record PartnerDetails(
    EnglishTestInput? EnglishTest,
    bool HasSkillsAssessment
);

public record EoiProfile(
    int Age,
    string AnzscoCode,
    EnglishTestInput English,
    EducationLevel Education,
    bool HasSpecialistEducation,
    bool AustralianStudy,
    bool ProfessionalYear,
    bool NaatiCcl,
    OverseasWorkYears OverseasWork,
    AustralianWorkYears AustralianWork,
    PartnerStatus PartnerStatus,
    PartnerDetails? PartnerDetails,
    string? TargetState
);
