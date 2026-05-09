namespace ImmiRank.Tests.Fixtures;

public static class FixtureGenerator
{
    public static string GenerateSampleSkillSelectCsv()
    {
        var path = Path.Combine(
            Directory.GetCurrentDirectory(), "Fixtures", "sample_skillselect.csv");

        if (File.Exists(path)) return path;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var lines = new[]
        {
            "As At Month,Visa Type,EOI Status,Occupations,Points,Count EOIs",
            "04/2026,189PTS Points-Tested Stream,SUBMITTED,261313 Software Engineer,85,410",
            "04/2026,189PTS Points-Tested Stream,SUBMITTED,261313 Software Engineer,90,280",
            "04/2026,190SAS Skilled Australian Sponsored,SUBMITTED,261313 Software Engineer,85,50",
            "04/2026,189PTS Points-Tested Stream,SUBMITTED,261312 Developer Programmer,70,<20",
            "04/2026,491SNR State or Territory Nominated - Regional,SUBMITTED,233211 Civil Engineer,75,120",
        };

        File.WriteAllLines(path, lines);
        return path;
    }

    public static string GenerateCsvWithNominatedState()
    {
        var path = Path.Combine(
            Directory.GetCurrentDirectory(), "Fixtures", "sample_with_state.csv");

        if (File.Exists(path)) return path;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var lines = new[]
        {
            "As At Month,Visa Type,EOI Status,Occupations,Nominated State,Points,Count EOIs",
            "04/2026,190SAS Skilled Australian Sponsored,SUBMITTED,261313 Software Engineer,SA,85,50",
            "04/2026,190SAS Skilled Australian Sponsored,SUBMITTED,261313 Software Engineer,NSW,85,120",
            "04/2026,491SNR State or Territory Nominated - Regional,SUBMITTED,233211 Civil Engineer,VIC,75,30",
        };

        File.WriteAllLines(path, lines);
        return path;
    }
}
