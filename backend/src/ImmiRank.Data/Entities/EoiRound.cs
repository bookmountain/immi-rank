namespace ImmiRank.Data.Entities;

public class EoiRound
{
    public Guid Id { get; set; }
    public DateOnly ReleaseDate { get; set; }
    public string Label { get; set; } = "";
    public DateTimeOffset ScrapedAt { get; set; }

    public ICollection<PoolSnapshot> PoolSnapshots { get; set; } = new List<PoolSnapshot>();
    public ICollection<InvitationRound> InvitationRounds { get; set; } = new List<InvitationRound>();
}
