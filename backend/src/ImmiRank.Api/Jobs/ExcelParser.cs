using ClosedXML.Excel;

namespace ImmiRank.Api.Jobs;

public record ParsedPoolRow(
    string VisaType,
    string AnzscoCode,
    string? State,
    int ScoreBand,
    int EoiCount
);

public static class ExcelParser
{
    // Column indices (1-based) in the SkillSelect Excel export
    private const int ColSubclass = 1;
    private const int ColAnzsco   = 2;
    private const int ColState    = 4;
    private const int ColScore    = 5;
    private const int ColEoiCount = 6;

    public static IList<ParsedPoolRow> Parse(string filePath)
    {
        using var wb = new XLWorkbook(filePath);
        var ws = wb.Worksheets.First();
        var rows = new List<ParsedPoolRow>();

        foreach (var row in ws.RowsUsed().Skip(1)) // skip header
        {
            var subclass  = row.Cell(ColSubclass).GetString().Trim();
            var anzsco    = row.Cell(ColAnzsco).GetString().Trim();
            var stateRaw  = row.Cell(ColState).GetString().Trim();
            var scoreBand = row.Cell(ColScore).GetValue<int>();
            var eoiCount  = row.Cell(ColEoiCount).GetValue<int>();

            if (string.IsNullOrEmpty(subclass) || string.IsNullOrEmpty(anzsco))
                continue;

            rows.Add(new ParsedPoolRow(
                subclass,
                anzsco,
                string.IsNullOrEmpty(stateRaw) ? null : stateRaw,
                scoreBand,
                eoiCount
            ));
        }

        return rows;
    }
}
