namespace ImmiRank.Data.Entities;

public class PoolSnapshot
{
    public Guid Id { get; set; }
    public Guid RoundId { get; set; }
    public EoiRound Round { get; set; } = null!;
    public string VisaType { get; set; } = "";   // "189" | "190" | "491SNR" | "491FSR"
    public string AnzscoCode { get; set; } = "";
    public string? State { get; set; }           // null for 189
    public int ScoreBand { get; set; }           // 65, 70, 75, ...
    public int EoiCount { get; set; }
}
