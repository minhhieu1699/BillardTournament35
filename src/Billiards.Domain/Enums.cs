namespace Billiards.Domain;

public enum TournamentStatus
{
    Draft = 0,
    RegistrationOpen = 1,
    RegistrationClosed = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5
}

public enum RegistrationStatus
{
    Pending = 0,
    Confirmed = 1,
    Paid = 2,
    Rejected = 3,
    Cancelled = 4,
    Waitlisted = 5
}

public enum Discipline
{
    Pool8 = 0,
    Pool9 = 1,
    Pool10 = 2,
    Carom3Cushion = 3,
    Snooker = 4,
    Other = 5
}

public enum TournamentFormat
{
    SingleElimination = 0,
    DoubleElimination = 1,
    RoundRobin = 2,
    GroupKnockout = 3
}

public enum WinCondition
{
    RaceTo = 0,
    BestOf = 1,
    FirstToPoints = 2
}

public enum ForfeitOutcome
{
    OpponentWins = 0,
    MatchVoid = 1
}

public enum MatchStatus
{
    Scheduled = 0,
    Completed = 1,
    Walkover = 2
}

public static class ScoreRanks
{
    public const string A = "A";
    public const string B = "B";
    public const string C = "C";
    public const string D = "D";
    public const string E = "E";
    public const string F = "F";
    public const string G = "G";
    public const string H = "H";

    public static readonly string[] All = [A, B, C, D, E, F, G, H];
}

public static class RoleCodes
{
    public const string SuperAdmin = "SuperAdmin";
    public const string TournamentAdmin = "TournamentAdmin";
    public const string Referee = "Referee";
    public const string Viewer = "Viewer";

    public static readonly string[] All =
    [
        SuperAdmin,
        TournamentAdmin,
        Referee,
        Viewer
    ];

    public static string DisplayName(string code) => code switch
    {
        SuperAdmin => "Quản trị hệ thống",
        TournamentAdmin => "Ban tổ chức",
        Referee => "Trọng tài",
        Viewer => "Người xem",
        _ => code
    };
}

public static class RankLevels
{
    public const string Beginner = "Beginner";
    public const string Intermediate = "Intermediate";
    public const string Advanced = "Advanced";
    public const string Master = "Master";
    public const string Professional = "Professional";

    public static readonly string[] All =
    [
        Beginner,
        Intermediate,
        Advanced,
        Master,
        Professional
    ];

    public static bool IsAllowed(string? value) =>
        value is not null && All.Contains(value);
}

public static class RankScoreRelations
{
    public const string Same = "Same";
    public const string WinnerHigher = "WinnerHigher";
    public const string WinnerLower = "WinnerLower";

    public static readonly string[] All = [Same, WinnerHigher, WinnerLower];

    public static bool IsAllowed(string? value) =>
        value is not null && All.Contains(value);
}

public static class RankingCriteriaCatalog
{
    public static readonly string[] Allowed =
    [
        "Points",
        "Wins",
        "Losses",
        "Draws",
        "FrameDifference",
        "FramesWon",
        "FramesLost",
        "HeadToHead"
    ];

    public static readonly string[] DefaultOrder =
    [
        "Points",
        "FrameDifference",
        "HeadToHead",
        "FramesWon"
    ];

    public static bool IsAllowed(string value) => Allowed.Contains(value);
}
