using FluentAssertions;
using ImmiRank.Api.Jobs;

namespace ImmiRank.Tests;

public class PoolSnapshotRowsTests
{
    [Fact]
    public void Consolidate_SumsRowsWithSameSnapshotKey()
    {
        var rows = new[]
        {
            new ParsedPoolRow("491SNR", "224711", null, 95, 30),
            new ParsedPoolRow("491SNR", "224711", null, 95, 40),
            new ParsedPoolRow("491FSR", "224711", null, 95, 15),
        };

        var consolidated = PoolSnapshotRows.Consolidate(rows);

        consolidated.Should().BeEquivalentTo(new[]
        {
            new ParsedPoolRow("491SNR", "224711", null, 95, 70),
            new ParsedPoolRow("491FSR", "224711", null, 95, 15),
        });
    }
}
