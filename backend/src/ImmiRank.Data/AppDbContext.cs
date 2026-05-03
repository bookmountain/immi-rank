using ImmiRank.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ImmiRank.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<EoiRound> EoiRounds => Set<EoiRound>();
    public DbSet<PoolSnapshot> PoolSnapshots => Set<PoolSnapshot>();
    public DbSet<InvitationRound> InvitationRounds => Set<InvitationRound>();
    public DbSet<Occupation> Occupations => Set<Occupation>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<EoiRound>(e => {
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).HasDefaultValueSql("gen_random_uuid()");
            e.HasIndex(r => r.ReleaseDate).IsUnique();
        });

        mb.Entity<PoolSnapshot>(e => {
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(s => s.VisaType).HasMaxLength(3);
            e.HasIndex(s => new { s.RoundId, s.VisaType, s.AnzscoCode, s.ScoreBand, s.State })
             .IsUnique();
        });

        mb.Entity<InvitationRound>(e => {
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).HasDefaultValueSql("gen_random_uuid()");
            e.Property(r => r.VisaType).HasMaxLength(3);
            e.HasIndex(r => new { r.RoundId, r.VisaType, r.AnzscoCode, r.State })
             .IsUnique();
        });

        mb.Entity<Occupation>(e => {
            e.HasKey(o => o.Code);
            e.Property(o => o.Code).HasMaxLength(6);
        });
    }
}
