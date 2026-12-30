using Billiards.Domain;

namespace Billiards.Application;

public record Page<T>(IReadOnlyList<T> Items, int Total, int PageNumber, int PageSize);

public record LoginRequest(string Email, string Password);

public record LoginResult(Guid UserId, string Email, string FullName, IReadOnlyList<string> Roles);

public record UserDto(Guid Id, string Email, string FullName, string? Phone, bool IsActive, IReadOnlyList<string> Roles, DateTime CreatedAt);

public record CreateUserRequest(string Email, string Password, string FullName, string? Phone, bool IsActive, string[] Roles);

public record UpdateUserRequest(string FullName, string? Phone, bool IsActive, string[] Roles);

public record ClubDto(Guid Id, string Name, string? City, int PlayerCount);

public record RankLevelDto(Guid Id, string Code, string Name, decimal SeedRating, int SortOrder, int PlayerCount);

public record UpsertRankLevelRequest(string Code, string Name, decimal SeedRating, int SortOrder);

public record ScoreRankDto(Guid Id, string Code, string Name, decimal MinRating, int SortOrder, int PlayerCount);

public record UpsertScoreRankRequest(string Code, string Name, decimal MinRating, int SortOrder);

public record RankScoreRuleDto(Guid Id, string Relation, int RankGap, decimal WinnerPoints, decimal LoserPoints);

public record UpsertRankScoreRuleRequest(string Relation, int RankGap, decimal WinnerPoints, decimal LoserPoints);

public record UpsertClubRequest(string Name, string? City);

public record PlayerTitleInput(string Title, int? Year);

public record PlayerDto(
    Guid Id,
    string Code,
    string FullName,
    string? AvatarUrl,
    DateOnly? DateOfBirth,
    string Phone,
    string? Address,
    Guid? ClubId,
    string? ClubName,
    string RankLevel,
    decimal Rating,
    string ScoreRank,
    int TournamentsJoined,
    IReadOnlyList<PlayerTitleInput> Titles,
    long Version);

public record PlayerParticipationDto(Guid TournamentId, string TournamentName, string TournamentCode, RegistrationStatus Status, DateOnly StartDate);

public record UpsertPlayerRequest(
    string FullName,
    string? AvatarUrl,
    DateOnly? DateOfBirth,
    string Phone,
    string? Address,
    Guid? ClubId,
    string RankLevel,
    PlayerTitleInput[]? Titles,
    long? Version);

public record PlayerQuery(string? Search, string? RankLevel, Guid? ClubId, int Page = 1, int PageSize = 20);

public record RulesInput(
    WinCondition WinCondition,
    int TargetValue,
    bool AllowDraw,
    int QualifiersPerGroup,
    int WinPoints,
    int DrawPoints,
    int LossPoints,
    ForfeitOutcome ForfeitOutcome,
    ForfeitOutcome NoShowOutcome,
    string[]? RankingCriteria);

public record UpsertTournamentRequest(
    string Code,
    string Name,
    string? BannerUrl,
    string Organizer,
    string Venue,
    DateOnly StartDate,
    DateOnly EndDate,
    DateOnly RegistrationDeadline,
    int MaxPlayers,
    Discipline Discipline,
    TournamentFormat Format,
    string? LawText,
    decimal? EntryFee,
    bool RequirePayment,
    bool IsPublic,
    RulesInput Rules,
    long? Version);

public record TournamentListItemDto(
    Guid Id,
    string Code,
    string Name,
    string Organizer,
    string Venue,
    DateOnly StartDate,
    DateOnly EndDate,
    Discipline Discipline,
    TournamentFormat Format,
    TournamentStatus Status,
    int MaxPlayers,
    int Occupied,
    int Pending,
    int Waitlisted,
    bool IsPublic,
    long Version);

public record TournamentDto(
    Guid Id,
    string Code,
    string Name,
    string? BannerUrl,
    string Organizer,
    string Venue,
    DateOnly StartDate,
    DateOnly EndDate,
    DateOnly RegistrationDeadline,
    int MaxPlayers,
    Discipline Discipline,
    TournamentFormat Format,
    string? LawText,
    decimal? EntryFee,
    bool RequirePayment,
    bool IsPublic,
    TournamentStatus Status,
    int Occupied,
    int Pending,
    int Waitlisted,
    int Rejected,
    RulesInput Rules,
    long Version,
    DateTime UpdatedAt);

public record TournamentQuery(string? Search, TournamentStatus? Status, Discipline? Discipline, int Page = 1, int PageSize = 20);

public record ChangeStatusRequest(TournamentStatus Status, long Version);

public record DuplicateTournamentRequest(string Code, string Name);

public record AuditDto(Guid Id, string Action, string Summary, DateTime CreatedAt, string? ActorName);

public record RegistrationDto(
    Guid Id,
    Guid TournamentId,
    Guid PlayerId,
    string PlayerCode,
    string PlayerName,
    string Phone,
    string? ClubName,
    string RankLevel,
    RegistrationStatus Status,
    int? WaitlistOrder,
    DateTime CreatedAt,
    DateTime? ConfirmedAt,
    long Version);

public record CreateRegistrationRequest(Guid PlayerId, bool AutoConfirm);

public record PublicRegisterRequest(string FullName, string Phone, string? ClubName, DateOnly? DateOfBirth, string? Address);

public record BulkIdsRequest(Guid[] Ids);

public record BulkConfirmResult(int Confirmed, int Skipped, IReadOnlyList<Guid> ConfirmedIds, IReadOnlyList<Guid> SkippedIds);

public record RegistrationQuery(RegistrationStatus? Status, string? Search);

public record PublicTournamentDto(
    Guid Id,
    string Code,
    string Name,
    string? BannerUrl,
    string Organizer,
    string Venue,
    DateOnly StartDate,
    DateOnly EndDate,
    DateOnly RegistrationDeadline,
    Discipline Discipline,
    TournamentFormat Format,
    TournamentStatus Status,
    int MaxPlayers,
    int Occupied,
    int Waitlisted,
    decimal? EntryFee,
    bool RequirePayment,
    string? LawText);

public record CreateMatchRequest(Guid PlayerAId, Guid PlayerBId, int RoundNumber, string? TableName);

public record RecordMatchRequest(int ScoreA, int ScoreB, bool Walkover, Guid? WinnerPlayerId, long Version);

public record MatchDto(
    Guid Id,
    Guid TournamentId,
    int RoundNumber,
    string? TableName,
    MatchStatus Status,
    Guid PlayerAId,
    string PlayerAName,
    string PlayerARank,
    decimal PlayerARating,
    Guid PlayerBId,
    string PlayerBName,
    string PlayerBRank,
    decimal PlayerBRating,
    int ScoreA,
    int ScoreB,
    Guid? WinnerPlayerId,
    bool IsDraw,
    decimal RatingDeltaA,
    decimal RatingDeltaB,
    int SuggestedHandicap,
    string? RankRelation,
    int RankGap,
    DateTime? PlayedAt,
    long Version);

public record StandingRowDto(
    int Place,
    Guid PlayerId,
    string PlayerCode,
    string PlayerName,
    string ScoreRank,
    decimal Rating,
    int Played,
    int Wins,
    int Losses,
    int Draws,
    int FramesWon,
    int FramesLost,
    int FrameDifference,
    decimal TablePoints,
    decimal RatingDelta);

public record RatingHistoryDto(
    Guid MatchId,
    Guid TournamentId,
    string TournamentName,
    DateTime PlayedAt,
    string OpponentName,
    int ScoreFor,
    int ScoreAgainst,
    decimal RatingBefore,
    decimal Delta,
    decimal RatingAfter,
    string RankBefore,
    string RankAfter);

public record PublicPlayerRatingDto(Guid Id, string Code, string FullName, string? ClubName, string ScoreRank, decimal Rating, int MatchesPlayed, int Wins);

public record PublicNewsDto(Guid Id, string Title, string? Body, DateOnly Date, string Venue);

public record RankMoveDto(Guid PlayerId, string PlayerName, string RankBefore, string RankAfter, decimal Delta, DateTime PlayedAt, string TournamentName);

public record PublicOverviewDto(
    int SeasonYear,
    int YearCount,
    int ClubCount,
    int PlayerCount,
    int TournamentCount,
    int MatchTotal,
    int MatchCompleted,
    int MatchUpcoming,
    IReadOnlyList<PublicPlayerRatingDto> FeaturedPlayers,
    IReadOnlyList<RankMoveDto> RankMoves,
    IReadOnlyList<PublicTournamentDto> Tournaments,
    IReadOnlyList<PublicNewsDto> News);

public record PublicScheduleItemDto(
    Guid Id,
    Guid TournamentId,
    string TournamentName,
    int RoundNumber,
    string? TableName,
    MatchStatus Status,
    string PlayerAName,
    string PlayerARank,
    string PlayerBName,
    string PlayerBRank,
    int ScoreA,
    int ScoreB,
    decimal RatingDeltaA,
    decimal RatingDeltaB,
    DateTime? PlayedAt);

public record PublicClubCardDto(Guid Id, string Name, string? City, int PlayerCount, decimal AverageRating);

public record PublicClubPlayerDto(Guid Id, string Code, string FullName, string ScoreRank, decimal Rating);

public record PublicClubDetailDto(Guid Id, string Name, string? City, int PlayerCount, decimal AverageRating, IReadOnlyList<PublicClubPlayerDto> Players);

public record PublicPlayerDetailDto(
    Guid Id,
    string Code,
    string FullName,
    Guid? ClubId,
    string? ClubName,
    string RankLevel,
    string ScoreRank,
    decimal Rating,
    int MatchesPlayed,
    int Wins,
    int Losses,
    IReadOnlyList<RatingHistoryDto> History);

public record NotificationDto(Guid Id, string Title, string Body, bool IsRead, DateTime CreatedAt, Guid? PlayerId);

public record DashboardDto(
    int TournamentTotal,
    int Draft,
    int RegistrationOpen,
    int Upcoming,
    int InProgress,
    int Completed,
    int PlayerTotal,
    int RegistrationPending,
    int RegistrationConfirmed,
    int RegistrationWaitlisted,
    IReadOnlyList<TournamentListItemDto> ActiveTournaments);

public record MeDto(Guid UserId, string Email, string FullName, IReadOnlyList<string> Roles, int UnreadNotifications);
