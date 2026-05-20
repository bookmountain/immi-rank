namespace ImmiRank.Api.Jobs;

public static class PoolSnapshotRows
{
    public static IList<ParsedPoolRow> Consolidate(IEnumerable<ParsedPoolRow> rows)
    {
        return rows
            .GroupBy(r => (r.VisaType, r.AnzscoCode, r.State, r.ScoreBand))
            .Select(g => new ParsedPoolRow(
                g.Key.VisaType,
                g.Key.AnzscoCode,
                g.Key.State,
                g.Key.ScoreBand,
                g.Sum(r => r.EoiCount)))
            .ToList();
    }
}
