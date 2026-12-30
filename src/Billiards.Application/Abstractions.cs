using Billiards.Domain;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<Club> Clubs { get; }
    DbSet<RankLevelConfig> RankLevels { get; }
    DbSet<ScoreRankConfig> ScoreRanks { get; }
    DbSet<RankScoreRule> RankScoreRules { get; }
    DbSet<Player> Players { get; }
    DbSet<PlayerTitle> PlayerTitles { get; }
    DbSet<Tournament> Tournaments { get; }
    DbSet<TournamentRules> TournamentRules { get; }
    DbSet<TournamentRegistration> Registrations { get; }
    DbSet<Match> Matches { get; }
    DbSet<RatingChange> RatingChanges { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<AuditLog> AuditLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICurrentUser
{
    Guid? UserId { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public class AppException : Exception
{
    public int StatusCode { get; }

    public AppException(int statusCode, string message) : base(message) => StatusCode = statusCode;
}

public class AuditRecorder
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;

    public AuditRecorder(IAppDbContext db, ICurrentUser current)
    {
        _db = db;
        _current = current;
    }

    public void Add(string action, string entityName, Guid entityId, Guid? tournamentId, string summary)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            ActorUserId = _current.UserId,
            TournamentId = tournamentId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId.ToString(),
            Summary = summary,
            CreatedAt = DateTime.UtcNow
        });
    }
}
