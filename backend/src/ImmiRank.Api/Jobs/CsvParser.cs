namespace ImmiRank.Api.Jobs;

public record ParsedPoolRow(
    string VisaType,
    string AnzscoCode,
    string? State,
    int ScoreBand,
    int EoiCount
);

/// <summary>
/// Parses the CSV exported from the SkillSelect Qlik dashboard.
///
/// Expected columns (when Occupations + Points are toggled on):
///   As At Month | Visa Type | EOI Status | Occupations | Points | Count EOIs
///
/// Visa Type values:  "189PTS Points-Tested Stream", "190SAS Skilled Australian Sponsored",
///                    "491FSR Family Sponsored - Regional", "491SNR State or Territory Nominated - Regional"
/// Occupations value: "261313 Software Engineer" (6-digit code + space + title)
/// Points value:      integer score band (65, 70, 75, ...)
/// Count EOIs:        integer or "&lt;20" (treated as 10)
/// </summary>
public static class CsvParser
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
        using var reader = new StreamReader(filePath);

        var headerLine = reader.ReadLine();
        if (headerLine is null) return rows;

        var headers = ParseCsvLine(headerLine);
        var colIndex = BuildColumnIndex(headers);

        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

            var fields = ParseCsvLine(line);
            var parsed = ParseRow(fields, colIndex);
            if (parsed is not null)
                rows.Add(parsed);
        }

        return rows;
    }

    private static ParsedPoolRow? ParseRow(string[] fields, ColumnIndex idx)
    {
        if (fields.Length <= idx.MaxIndex) return null;

        var visaTypeRaw = fields[idx.VisaType].Trim();
        var statusRaw = fields[idx.EoiStatus].Trim();
        var occupationRaw = fields[idx.Occupations].Trim();
        var pointsRaw = fields[idx.Points].Trim();
        var countRaw = fields[idx.CountEois].Trim();

        if (!statusRaw.Equals("SUBMITTED", StringComparison.OrdinalIgnoreCase))
            return null;

        // Extract visa type prefix (e.g., "189PTS" from "189PTS Points-Tested Stream")
        var visaPrefix = visaTypeRaw.Split(' ', 2)[0];
        if (!VisaTypeMap.TryGetValue(visaPrefix, out var visaType))
            return null; // Skip visa types we don't care about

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
            eoiCount = 10; // approximate
        else if (!int.TryParse(countRaw, out eoiCount))
            return null;

        // State: extract from Nominated State column if present, otherwise null
        string? state = null;
        if (idx.NominatedState >= 0 && fields.Length > idx.NominatedState)
        {
            var stateRaw = fields[idx.NominatedState].Trim();
            if (!string.IsNullOrEmpty(stateRaw))
                state = stateRaw;
        }

        return new ParsedPoolRow(visaType, anzscoCode, state, scoreBand, eoiCount);
    }

    private static ColumnIndex BuildColumnIndex(string[] headers)
    {
        int visaType = -1, eoiStatus = -1, occupations = -1, points = -1, countEois = -1, nominatedState = -1;

        for (int i = 0; i < headers.Length; i++)
        {
            var h = headers[i].Trim().ToLowerInvariant();
            if (h.Contains("visa type")) visaType = i;
            else if (h.Contains("eoi status")) eoiStatus = i;
            else if (h.Contains("occupation") && !h.Contains("group")) occupations = i;
            else if (h == "points") points = i;
            else if (h.Contains("count")) countEois = i;
            else if (h.Contains("nominated state") || h.Contains("state")) nominatedState = i;
        }

        if (visaType < 0 || eoiStatus < 0 || occupations < 0 || points < 0 || countEois < 0)
            throw new InvalidOperationException(
                $"Missing required CSV columns. Found: VisaType={visaType}, EoiStatus={eoiStatus}, Occupations={occupations}, Points={points}, CountEOIs={countEois}. " +
                $"Headers: [{string.Join(", ", headers)}]");

        return new ColumnIndex(visaType, eoiStatus, occupations, points, countEois, nominatedState);
    }

    private record ColumnIndex(
        int VisaType, int EoiStatus, int Occupations, int Points, int CountEois, int NominatedState)
    {
        public int MaxIndex => new[] { VisaType, EoiStatus, Occupations, Points, CountEois, NominatedState }
            .Where(i => i >= 0).Max();
    }

    /// <summary>
    /// Simple CSV line parser that handles quoted fields with commas inside.
    /// </summary>
    private static string[] ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new System.Text.StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++; // skip escaped quote
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString());
        return fields.ToArray();
    }
}
