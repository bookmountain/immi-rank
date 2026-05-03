namespace ImmiRank.Data.Entities;

public class InvitationRound
{
    public Guid Id { get; set; }
    public Guid RoundId { get; set; }
    public EoiRound Round { get; set; } = null!;
    public string VisaType { get; set; } = "";
    public string AnzscoCode { get; set; } = "";
    public string? State { get; set; }
    public int CutoffScore { get; set; }
    public int InvitationsIssued { get; set; }
}
