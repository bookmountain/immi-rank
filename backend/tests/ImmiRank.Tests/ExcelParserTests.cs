using FluentAssertions;
using ImmiRank.Api.Jobs;
using ImmiRank.Tests.Fixtures;

namespace ImmiRank.Tests;

public class ExcelParserTests
{
    private readonly string _fixturePath = FixtureGenerator.GenerateSampleSkillSelectXlsx();

    [Fact]
    public void Parse_ReturnsCorrectRowCount()
    {
        var rows = ExcelParser.Parse(_fixturePath);
        rows.Should().HaveCount(3);
    }

    [Fact]
    public void Parse_MapsColumnsCorrectly()
    {
        var rows = ExcelParser.Parse(_fixturePath);
        var first = rows[0];

        first.VisaType.Should().Be("189");
        first.AnzscoCode.Should().Be("261313");
        first.State.Should().BeNull();
        first.ScoreBand.Should().Be(85);
        first.EoiCount.Should().Be(410);
    }

    [Fact]
    public void Parse_MapsStateForNon189()
    {
        var rows = ExcelParser.Parse(_fixturePath);
        var stateRow = rows.Single(r => r.VisaType == "190");
        stateRow.State.Should().Be("SA");
    }
}
