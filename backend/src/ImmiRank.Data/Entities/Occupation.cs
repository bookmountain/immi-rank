namespace ImmiRank.Data.Entities;

public class Occupation
{
    public string Code { get; set; } = "";       // ANZSCO primary key
    public string Title { get; set; } = "";
    public int SkillLevel { get; set; }
    public bool OnMltssl { get; set; }           // 189 eligible
    public bool OnStsol { get; set; }            // 190/491 eligible
}
