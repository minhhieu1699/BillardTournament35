namespace Billiards.Domain;

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

public class Role
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}

public class UserRole
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid RoleId { get; set; }
    public Role Role { get; set; } = null!;
}

public class Club
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string? City { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<Player> Players { get; set; } = new List<Player>();
}

public class RankLevelConfig
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal SeedRating { get; set; }
    public int SortOrder { get; set; }
}

public class ScoreRankConfig
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal MinRating { get; set; }
    public int SortOrder { get; set; }
}

public record ScoreRankBand(string Code, decimal MinRating, int SortOrder);

public class RankScoreRule
{
    public Guid Id { get; set; }
    public string Relation { get; set; } = RankScoreRelations.Same;
    public int RankGap { get; set; }
    public decimal WinnerPoints { get; set; }
    public decimal LoserPoints { get; set; }
}

public record RankScoreRuleBand(string Relation, int RankGap, decimal WinnerPoints, decimal LoserPoints);

public class Player
{
    public Guid Id { get; set; }
    public int Sequence { get; set; }
    public string Code { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string Phone { get; set; } = "";
    public string? Address { get; set; }
    public Guid? ClubId { get; set; }
    public Club? Club { get; set; }
    public string RankLevel { get; set; } = RankLevels.Beginner;
    public decimal RatingSeed { get; set; } = 600m;
    public decimal Rating { get; set; } = 600m;
    public string ScoreRank { get; set; } = ScoreRanks.H;
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; }
    public long Version { get; set; }
    public ICollection<PlayerTitle> Titles { get; set; } = new List<PlayerTitle>();
    public ICollection<TournamentRegistration> Registrations { get; set; } = new List<TournamentRegistration>();
}

public class PlayerTitle
{
    public Guid Id { get; set; }
    public Guid PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public string Title { get; set; } = "";
    public int? Year { get; set; }
}

public class Tournament
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? BannerUrl { get; set; }
    public string Organizer { get; set; } = "";
    public string Venue { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateOnly RegistrationDeadline { get; set; }
    public int MaxPlayers { get; set; }
    public Discipline Discipline { get; set; }
    public TournamentFormat Format { get; set; }
    public string? LawText { get; set; }
    public decimal? EntryFee { get; set; }
    public bool RequirePayment { get; set; }
    public bool IsPublic { get; set; } = true;
    public TournamentStatus Status { get; set; }
    public TournamentStatus? StatusBeforeCancel { get; set; }
    public long Version { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public TournamentRules? Rules { get; set; }
    public ICollection<TournamentRegistration> Registrations { get; set; } = new List<TournamentRegistration>();
}

public class TournamentRules
{
    public Guid TournamentId { get; set; }
    public Tournament Tournament { get; set; } = null!;
    public WinCondition WinCondition { get; set; }
    public int TargetValue { get; set; }
    public bool AllowDraw { get; set; }
    public int QualifiersPerGroup { get; set; } = 1;
    public int WinPoints { get; set; } = 2;
    public int DrawPoints { get; set; } = 1;
    public int LossPoints { get; set; }
    public ForfeitOutcome ForfeitOutcome { get; set; } = ForfeitOutcome.OpponentWins;
    public ForfeitOutcome NoShowOutcome { get; set; } = ForfeitOutcome.OpponentWins;
    public string RankingCriteria { get; set; } = "";
}

public class TournamentRegistration
{
    public Guid Id { get; set; }
    public Guid TournamentId { get; set; }
    public Tournament Tournament { get; set; } = null!;
    public Guid PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public RegistrationStatus Status { get; set; }
    public int? WaitlistOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public long Version { get; set; }
}

public class Match
{
    public Guid Id { get; set; }
    public Guid TournamentId { get; set; }
    public Tournament Tournament { get; set; } = null!;
    public Guid PlayerAId { get; set; }
    public Player PlayerA { get; set; } = null!;
    public Guid PlayerBId { get; set; }
    public Player PlayerB { get; set; } = null!;
    public int RoundNumber { get; set; } = 1;
    public string? TableName { get; set; }
    public MatchStatus Status { get; set; } = MatchStatus.Scheduled;
    public int ScoreA { get; set; }
    public int ScoreB { get; set; }
    public Guid? WinnerPlayerId { get; set; }
    public bool IsDraw { get; set; }
    public decimal RatingBeforeA { get; set; }
    public decimal RatingBeforeB { get; set; }
    public string? RankBeforeA { get; set; }
    public string? RankBeforeB { get; set; }
    public decimal RatingDeltaA { get; set; }
    public decimal RatingDeltaB { get; set; }
    public DateTime? PlayedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public long Version { get; set; }
}

public class RatingChange
{
    public Guid Id { get; set; }
    public Guid MatchId { get; set; }
    public Match Match { get; set; } = null!;
    public Guid PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public Guid TournamentId { get; set; }
    public decimal RatingBefore { get; set; }
    public decimal Delta { get; set; }
    public decimal RatingAfter { get; set; }
    public string RankBefore { get; set; } = "";
    public string RankAfter { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class Notification
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    public Guid? PlayerId { get; set; }
    public Player? Player { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuditLog
{
    public Guid Id { get; set; }
    public Guid? ActorUserId { get; set; }
    public Guid? TournamentId { get; set; }
    public string Action { get; set; } = "";
    public string EntityName { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string Summary { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
