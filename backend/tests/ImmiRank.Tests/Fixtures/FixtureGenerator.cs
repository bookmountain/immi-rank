using ClosedXML.Excel;

namespace ImmiRank.Tests.Fixtures;

public static class FixtureGenerator
{
    public static string GenerateSampleSkillSelectXlsx()
    {
        var path = Path.Combine(
            Directory.GetCurrentDirectory(), "Fixtures", "sample_skillselect.xlsx");

        if (File.Exists(path)) return path;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("EOI Data");

        // Headers (row 1)
        ws.Cell(1, 1).Value = "Subclass";
        ws.Cell(1, 2).Value = "ANZSCO Code";
        ws.Cell(1, 3).Value = "Occupation";
        ws.Cell(1, 4).Value = "State/Territory";
        ws.Cell(1, 5).Value = "Points Score";
        ws.Cell(1, 6).Value = "Number of EOIs";

        // Row 2: 189 Software Engineer, no state, band 85, 410 EOIs
        ws.Cell(2, 1).Value = "189"; ws.Cell(2, 2).Value = "261313";
        ws.Cell(2, 3).Value = "Software Engineer"; ws.Cell(2, 4).Value = "";
        ws.Cell(2, 5).Value = 85; ws.Cell(2, 6).Value = 410;

        // Row 3: 189 Software Engineer, no state, band 90, 280 EOIs
        ws.Cell(3, 1).Value = "189"; ws.Cell(3, 2).Value = "261313";
        ws.Cell(3, 3).Value = "Software Engineer"; ws.Cell(3, 4).Value = "";
        ws.Cell(3, 5).Value = 90; ws.Cell(3, 6).Value = 280;

        // Row 4: 190 Software Engineer, state SA, band 85, 50 EOIs
        ws.Cell(4, 1).Value = "190"; ws.Cell(4, 2).Value = "261313";
        ws.Cell(4, 3).Value = "Software Engineer"; ws.Cell(4, 4).Value = "SA";
        ws.Cell(4, 5).Value = 85; ws.Cell(4, 6).Value = 50;

        wb.SaveAs(path);
        return path;
    }
}
