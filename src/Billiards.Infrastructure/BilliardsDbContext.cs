using Billiards.Application;
using Billiards.Domain;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Infrastructure;

public class BilliardsDbContext : DbContext, IAppDbContext
{
    public BilliardsDbContext(DbContextOptions<BilliardsDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Club> Clubs => Set<Club>();
    public DbSet<RankLevelConfig> RankLevels => Set<RankLevelConfig>();
    public DbSet<ScoreRankConfig> ScoreRanks => Set<ScoreRankConfig>();
    public DbSet<RankScoreRule> RankScoreRules => Set<RankScoreRule>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<PlayerTitle> PlayerTitles => Set<PlayerTitle>();
    public DbSet<Tournament> Tournaments => Set<Tournament>();
    public DbSet<TournamentRules> TournamentRules => Set<TournamentRules>();
    public DbSet<TournamentRegistration> Registrations => Set<TournamentRegistration>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<RatingChange> RatingChanges => Set<RatingChange>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Email).HasMaxLength(200);
            e.Property(x => x.FullName).HasMaxLength(200);
            e.Property(x => x.Phone).HasMaxLength(32);
        });

        modelBuilder.Entity<Role>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(64);
            e.Property(x => x.Name).HasMaxLength(120);
        });

        modelBuilder.Entity<UserRole>(e =>
        {
            e.HasKey(x => new { x.UserId, x.RoleId });
            e.HasOne(x => x.User).WithMany(x => x.UserRoles).HasForeignKey(x => x.UserId);
            e.HasOne(x => x.Role).WithMany(x => x.UserRoles).HasForeignKey(x => x.RoleId);
        });

        modelBuilder.Entity<Club>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.City).HasMaxLength(120);
        });

        modelBuilder.Entity<RankLevelConfig>(e =>
        {
            e.ToTable("RankLevels");
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(32);
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.SeedRating).HasPrecision(8, 1);
        });

        modelBuilder.Entity<ScoreRankConfig>(e =>
        {
            e.ToTable("ScoreRanks");
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.MinRating).IsUnique();
            e.Property(x => x.Code).HasMaxLength(8);
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.MinRating).HasPrecision(8, 1);
        });

        modelBuilder.Entity<RankScoreRule>(e =>
        {
            e.ToTable("RankScoreRules");
            e.HasIndex(x => new { x.Relation, x.RankGap }).IsUnique();
            e.Property(x => x.Relation).HasMaxLength(32);
            e.Property(x => x.WinnerPoints).HasPrecision(8, 1);
            e.Property(x => x.LoserPoints).HasPrecision(8, 1);
        });

        modelBuilder.Entity<Player>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.Phone).IsUnique();
            e.HasIndex(x => x.Sequence).IsUnique();
            e.Property(x => x.Code).HasMaxLength(32);
            e.Property(x => x.FullName).HasMaxLength(200);
            e.Property(x => x.Phone).HasMaxLength(32);
            e.Property(x => x.RankLevel).HasMaxLength(32);
            e.Property(x => x.ScoreRank).HasMaxLength(8);
            e.Property(x => x.Rating).HasPrecision(8, 1);
            e.Property(x => x.RatingSeed).HasPrecision(8, 1);
            e.Property(x => x.Address).HasMaxLength(300);
            e.Property(x => x.AvatarUrl).HasMaxLength(500);
            e.HasOne(x => x.Club).WithMany(x => x.Players).HasForeignKey(x => x.ClubId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<PlayerTitle>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.HasOne(x => x.Player).WithMany(x => x.Titles).HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tournament>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(32);
            e.Property(x => x.Name).HasMaxLength(200);
            e.Property(x => x.Organizer).HasMaxLength(200);
            e.Property(x => x.Venue).HasMaxLength(200);
            e.Property(x => x.BannerUrl).HasMaxLength(500);
            e.Property(x => x.LawText).HasMaxLength(4000);
            e.Property(x => x.EntryFee).HasPrecision(12, 0);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.StatusBeforeCancel).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.Discipline).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.Format).HasConversion<string>().HasMaxLength(32);
            e.HasOne(x => x.Rules).WithOne(x => x.Tournament).HasForeignKey<TournamentRules>(x => x.TournamentId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TournamentRules>(e =>
        {
            e.HasKey(x => x.TournamentId);
            e.Property(x => x.WinCondition).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.ForfeitOutcome).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.NoShowOutcome).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.RankingCriteria).HasMaxLength(500);
        });

        modelBuilder.Entity<TournamentRegistration>(e =>
        {
            e.HasIndex(x => new { x.TournamentId, x.PlayerId }).IsUnique();
            e.HasIndex(x => new { x.TournamentId, x.Status });
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            e.HasOne(x => x.Tournament).WithMany(x => x.Registrations).HasForeignKey(x => x.TournamentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Player).WithMany(x => x.Registrations).HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Match>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.TableName).HasMaxLength(64);
            e.Property(x => x.RatingBeforeA).HasPrecision(8, 1);
            e.Property(x => x.RatingBeforeB).HasPrecision(8, 1);
            e.Property(x => x.RankBeforeA).HasMaxLength(8);
            e.Property(x => x.RankBeforeB).HasMaxLength(8);
            e.Property(x => x.RatingDeltaA).HasPrecision(8, 1);
            e.Property(x => x.RatingDeltaB).HasPrecision(8, 1);
            e.HasIndex(x => new { x.TournamentId, x.RoundNumber });
            e.HasOne(x => x.Tournament).WithMany().HasForeignKey(x => x.TournamentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.PlayerA).WithMany().HasForeignKey(x => x.PlayerAId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PlayerB).WithMany().HasForeignKey(x => x.PlayerBId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RatingChange>(e =>
        {
            e.Property(x => x.RatingBefore).HasPrecision(8, 1);
            e.Property(x => x.Delta).HasPrecision(8, 1);
            e.Property(x => x.RatingAfter).HasPrecision(8, 1);
            e.Property(x => x.RankBefore).HasMaxLength(8);
            e.Property(x => x.RankAfter).HasMaxLength(8);
            e.HasIndex(x => x.PlayerId);
            e.HasIndex(x => x.MatchId);
            e.HasOne(x => x.Match).WithMany().HasForeignKey(x => x.MatchId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200);
            e.Property(x => x.Body).HasMaxLength(1000);
            e.HasIndex(x => x.UserId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Player).WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.Property(x => x.Action).HasMaxLength(64);
            e.Property(x => x.EntityName).HasMaxLength(64);
            e.Property(x => x.EntityId).HasMaxLength(64);
            e.Property(x => x.Summary).HasMaxLength(500);
            e.HasIndex(x => x.TournamentId);
            e.HasIndex(x => x.CreatedAt);
        });
    }
}
