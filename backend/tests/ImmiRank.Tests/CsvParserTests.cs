using FluentAssertions;
using ImmiRank.Api.Jobs;
using ImmiRank.Tests.Fixtures;

namespace ImmiRank.Tests;

public class CsvParserTests
{
    private readonly string _fixturePath = FixtureGenerator.GenerateSampleSkillSelectCsv();

    [Fact]
    public void Parse_ReturnsCorrectRowCount()
    {
        var rows = CsvParser.Parse(_fixturePath);
        rows.Should().HaveCount(6);
    }

    [Fact]
    public void Parse_MapsVisaTypeCorrectly()
    {
        var rows = CsvParser.Parse(_fixturePath);
        var first = rows[0];

        first.VisaType.Should().Be("189");
        first.AnzscoCode.Should().Be("261313");
        first.ScoreBand.Should().Be(85);
        first.EoiCount.Should().Be(410);
        first.State.Should().BeNull();
    }

    [Fact]
    public void Parse_Maps190ToCorrectVisaType()
    {
        var rows = CsvParser.Parse(_fixturePath);
        var row190 = rows.First(r => r.VisaType == "190");
        row190.AnzscoCode.Should().Be("261313");
        row190.ScoreBand.Should().Be(85);
        row190.EoiCount.Should().Be(50);
    }

    [Fact]
    public void Parse_Maps491CorrectlyFromSNR()
    {
        var rows = CsvParser.Parse(_fixturePath);
        var row491 = rows.First(r => r.VisaType == "491SNR");
        row491.AnzscoCode.Should().Be("233211");
        row491.ScoreBand.Should().Be(75);
        row491.EoiCount.Should().Be(120);
    }

    [Fact]
    public void Parse_Maps491FamilySponsoredSeparatelyFromStateNominated()
    {
        var rows = CsvParser.Parse(_fixturePath);

        rows.Should().ContainSingle(r => r.VisaType == "491SNR");
        rows.Should().ContainSingle(r => r.VisaType == "491FSR");
    }

    [Fact]
    public void Parse_IgnoresNonSubmittedRows()
    {
        var rows = CsvParser.Parse(_fixturePath);

        rows.Should().NotContain(r => r.ScoreBand == 95 && r.EoiCount == 999);
    }

    [Fact]
    public void Parse_HandlesLessThan20AsApproximate()
    {
        var rows = CsvParser.Parse(_fixturePath);
        var smallRow = rows.First(r => r.AnzscoCode == "261312");
        smallRow.EoiCount.Should().Be(10); // "<20" → 10
    }

    [Fact]
    public void Parse_ExtractsAnzscoCodeFromOccupationField()
    {
        var rows = CsvParser.Parse(_fixturePath);
        rows.Should().AllSatisfy(r =>
        {
            r.AnzscoCode.Should().HaveLength(6);
            r.AnzscoCode.Should().MatchRegex(@"^\d{6}$");
        });
    }

    [Fact]
    public void Parse_IgnoresUnknownVisaTypes()
    {
        var path = Path.Combine(
            Directory.GetCurrentDirectory(), "Fixtures", "sample_unknown_visa.csv");

        File.WriteAllLines(path, new[]
        {
            "As At Month,Visa Type,EOI Status,Occupations,Points,Count EOIs",
            "04/2026,132SBH Significant Business History,CLOSED,261313 Software Engineer,85,100",
            "04/2026,189PTS Points-Tested Stream,SUBMITTED,261313 Software Engineer,85,200",
        });

        var rows = CsvParser.Parse(path);
        rows.Should().HaveCount(1);
        rows[0].VisaType.Should().Be("189");
    }

    [Fact]
    public void Parse_WithNominatedStateColumn_ExtractsState()
    {
        var path = FixtureGenerator.GenerateCsvWithNominatedState();
        var rows = CsvParser.Parse(path);

        rows.Should().HaveCount(3);

        var saRow = rows.First(r => r.State == "SA");
        saRow.VisaType.Should().Be("190");
        saRow.AnzscoCode.Should().Be("261313");

        var nswRow = rows.First(r => r.State == "NSW");
        nswRow.VisaType.Should().Be("190");
        nswRow.EoiCount.Should().Be(120);

        var vicRow = rows.First(r => r.State == "VIC");
        vicRow.VisaType.Should().Be("491SNR");
    }
}
