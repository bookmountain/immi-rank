using ClosedXML.Excel;

namespace ImmiRank.Api.Jobs;

/// <summary>
/// Parses the XLSX exported from the SkillSelect Qlik dashboard.
///
/// Expected columns (when Occupations + Points are toggled on):
///   As At Month | Visa Type | EOI Status | Occupation | Points | Count EOIs
///
/// Uses the same visa type mapping and parsing logic as CsvParser.
/// </summary>
public static class ExcelParser
{
    // Map Qlik visa type prefixes to our short codes
    private static readonly Dictionary<string, string> VisaTypeMap = new()
    {
        ["189PTS"] = "189",
        ["190SAS"] = "190",
        ["491FSR"] = "491FSR",
        ["491SNR"] = "491SNR",
    };

    public static IList<ParsedPoolRow> Parse(string filePath)
    {
        var rows = new List<ParsedPoolRow>();

        using var workbook = new XLWorkbook(filePath);
        var sheet = workbook.Worksheets.First();

        // Find header row and build column index
        var headerRow = sheet.Row(1);
        var headers = new List<string>();
        var lastCol = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
        for (int col = 1; col <= lastCol; col++)
            headers.Add(headerRow.Cell(col).GetString().Trim());

        var colIndex = BuildColumnIndex(headers);

        // Parse data rows
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
        for (int row = 2; row <= lastRow; row++)
        {
            var parsed = ParseRow(sheet.Row(row), colIndex);
            if (parsed is not null)
                rows.Add(parsed);
        }

        return rows;
    }

    private static ParsedPoolRow? ParseRow(IXLRow row, ColumnIndex idx)
    {
        var visaTypeRaw = row.Cell(idx.VisaType).GetString().Trim();
        var statusRaw = row.Cell(idx.EoiStatus).GetString().Trim();
        var occupationRaw = row.Cell(idx.Occupations).GetString().Trim();
        var pointsRaw = row.Cell(idx.Points).GetString().Trim();
        var countRaw = row.Cell(idx.CountEois).GetString().Trim();

        if (string.IsNullOrEmpty(visaTypeRaw) || string.IsNullOrEmpty(occupationRaw))
            return null;

        if (!statusRaw.Equals("SUBMITTED", StringComparison.OrdinalIgnoreCase))
            return null;

        // Extract visa type prefix (e.g., "189PTS" from "189PTS Points-Tested Stream")
        var visaPrefix = visaTypeRaw.Split(' ', 2)[0];
        if (!VisaTypeMap.TryGetValue(visaPrefix, out var visaType))
            return null;

        // Extract ANZSCO code (first 6 digits from "261313 Software Engineer")
        if (occupationRaw.Length < 6) return null;
        var anzscoCode = occupationRaw[..6];
        if (!anzscoCode.All(char.IsDigit)) return null;

        // Parse points score band
        if (!int.TryParse(pointsRaw, out var scoreBand))
            return null;

        // Parse EOI count — "<20" is shown for counts below 20, treat as 10
        int eoiCount;
        if (countRaw.StartsWith("<"))
            eoiCount = 10;
        else if (!int.TryParse(countRaw, out eoiCount))
            return null;

        // State: extract from Nominated State column if present, otherwise null
        string? state = null;
        if (idx.NominatedState > 0)
        {
            var stateRaw = row.Cell(idx.NominatedState).GetString().Trim();
            if (!string.IsNullOrEmpty(stateRaw))
                state = stateRaw;
        }

        return new ParsedPoolRow(visaType, anzscoCode, state, scoreBand, eoiCount);
    }

    private static ColumnIndex BuildColumnIndex(List<string> headers)
    {
        int visaType = -1, eoiStatus = -1, occupations = -1, points = -1, countEois = -1, nominatedState = -1;

        for (int i = 0; i < headers.Count; i++)
        {
            var h = headers[i].ToLowerInvariant();
            if (h.Contains("visa type")) visaType = i + 1; // ClosedXML is 1-based
            else if (h.Contains("eoi status")) eoiStatus = i + 1;
            else if (h.Contains("occupation")) occupations = i + 1;
            else if (h == "points") points = i + 1;
            else if (h.Contains("count")) countEois = i + 1;
            else if (h.Contains("nominated state") || h.Contains("state")) nominatedState = i + 1;
        }

        if (visaType < 0 || eoiStatus < 0 || occupations < 0 || points < 0 || countEois < 0)
            throw new InvalidOperationException(
                $"Missing required columns. Found: VisaType={visaType}, EoiStatus={eoiStatus}, Occupations={occupations}, Points={points}, CountEOIs={countEois}. " +
                $"Headers: [{string.Join(", ", headers)}]");

        return new ColumnIndex(visaType, eoiStatus, occupations, points, countEois, nominatedState);
    }

    private record ColumnIndex(
        int VisaType, int EoiStatus, int Occupations, int Points, int CountEois, int NominatedState);
}
