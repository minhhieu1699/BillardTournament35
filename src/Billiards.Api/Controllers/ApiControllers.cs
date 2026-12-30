using Billiards.Application;
using Billiards.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Billiards.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly JwtTokenService _tokens;

    public AuthController(AuthService auth, JwtTokenService tokens)
    {
        _auth = auth;
        _tokens = tokens;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await _auth.LoginAsync(request, ct);
        return Ok(new
        {
            accessToken = _tokens.Create(result),
            user = result
        });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<MeDto> Me(CancellationToken ct)
    {
        var id = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(id, out var userId))
            throw new AppException(401, "Phiên đăng nhập không còn hợp lệ.");
        return await _auth.MeAsync(userId, ct);
    }
}

[ApiController]
[Authorize(Roles = RoleCodes.SuperAdmin)]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly UserService _users;

    public UsersController(UserService users) => _users = users;

    [HttpGet]
    public Task<IReadOnlyList<UserDto>> List(CancellationToken ct) => _users.ListAsync(ct);

    [HttpPost]
    public Task<UserDto> Create(CreateUserRequest request, CancellationToken ct) => _users.CreateAsync(request, ct);

    [HttpPut("{id:guid}")]
    public Task<UserDto> Update(Guid id, UpdateUserRequest request, CancellationToken ct) => _users.UpdateAsync(id, request, ct);
}

[ApiController]
[Authorize]
[Route("api/clubs")]
public class ClubsController : ControllerBase
{
    private readonly ClubService _clubs;

    public ClubsController(ClubService clubs) => _clubs = clubs;

    [HttpGet]
    public Task<IReadOnlyList<ClubDto>> List(CancellationToken ct) => _clubs.ListAsync(ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost]
    public Task<ClubDto> Create(UpsertClubRequest request, CancellationToken ct) => _clubs.CreateAsync(request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPut("{id:guid}")]
    public Task<ClubDto> Update(Guid id, UpsertClubRequest request, CancellationToken ct) => _clubs.UpdateAsync(id, request, ct);
}

[ApiController]
[Authorize]
[Route("api/rank-config")]
public class RankConfigController : ControllerBase
{
    private readonly RankConfigService _ranks;
    private readonly MatchService _matches;

    public RankConfigController(RankConfigService ranks, MatchService matches)
    {
        _ranks = ranks;
        _matches = matches;
    }

    [HttpGet("levels")]
    public Task<IReadOnlyList<RankLevelDto>> Levels(CancellationToken ct) => _ranks.ListLevelsAsync(ct);

    [HttpGet("ranks")]
    public Task<IReadOnlyList<ScoreRankDto>> Ranks(CancellationToken ct) => _ranks.ListRanksAsync(ct);

    [HttpGet("score-rules")]
    public Task<IReadOnlyList<RankScoreRuleDto>> ScoreRules(CancellationToken ct) => _ranks.ListScoreRulesAsync(ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("levels")]
    public Task<RankLevelDto> CreateLevel(UpsertRankLevelRequest request, CancellationToken ct) => _ranks.CreateLevelAsync(request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPut("levels/{id:guid}")]
    public Task<RankLevelDto> UpdateLevel(Guid id, UpsertRankLevelRequest request, CancellationToken ct) => _ranks.UpdateLevelAsync(id, request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpDelete("levels/{id:guid}")]
    public async Task<IActionResult> DeleteLevel(Guid id, CancellationToken ct)
    {
        await _ranks.DeleteLevelAsync(id, ct);
        return NoContent();
    }

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("ranks")]
    public Task<ScoreRankDto> CreateRank(UpsertScoreRankRequest request, CancellationToken ct) => _ranks.CreateRankAsync(request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPut("ranks/{id:guid}")]
    public Task<ScoreRankDto> UpdateRank(Guid id, UpsertScoreRankRequest request, CancellationToken ct) => _ranks.UpdateRankAsync(id, request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpDelete("ranks/{id:guid}")]
    public async Task<IActionResult> DeleteRank(Guid id, CancellationToken ct)
    {
        await _ranks.DeleteRankAsync(id, ct);
        return NoContent();
    }

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("score-rules")]
    public async Task<RankScoreRuleDto> CreateScoreRule(UpsertRankScoreRuleRequest request, CancellationToken ct)
    {
        var created = await _ranks.CreateScoreRuleAsync(request, ct);
        await _matches.RebuildRatingsAsync(ct);
        return created;
    }

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPut("score-rules/{id:guid}")]
    public async Task<RankScoreRuleDto> UpdateScoreRule(Guid id, UpsertRankScoreRuleRequest request, CancellationToken ct)
    {
        var updated = await _ranks.UpdateScoreRuleAsync(id, request, ct);
        await _matches.RebuildRatingsAsync(ct);
        return updated;
    }

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpDelete("score-rules/{id:guid}")]
    public async Task<IActionResult> DeleteScoreRule(Guid id, CancellationToken ct)
    {
        await _ranks.DeleteScoreRuleAsync(id, ct);
        await _matches.RebuildRatingsAsync(ct);
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("api/players")]
public class PlayersController : ControllerBase
{
    private readonly PlayerService _players;

    public PlayersController(PlayerService players) => _players = players;

    [HttpGet]
    public Task<Page<PlayerDto>> List([FromQuery] string? search, [FromQuery] string? rankLevel, [FromQuery] Guid? clubId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        _players.ListAsync(new PlayerQuery(search, rankLevel, clubId, page, pageSize), ct);

    [HttpGet("{id:guid}")]
    public Task<PlayerDto> Get(Guid id, CancellationToken ct) => _players.GetAsync(id, ct);

    [HttpGet("{id:guid}/history")]
    public Task<IReadOnlyList<PlayerParticipationDto>> History(Guid id, CancellationToken ct) => _players.HistoryAsync(id, ct);

    [HttpGet("{id:guid}/rating-history")]
    public Task<IReadOnlyList<RatingHistoryDto>> RatingHistory(Guid id, [FromServices] MatchService matches, CancellationToken ct) =>
        matches.PlayerHistoryAsync(id, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost]
    public Task<PlayerDto> Create(UpsertPlayerRequest request, CancellationToken ct) => _players.CreateAsync(request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPut("{id:guid}")]
    public Task<PlayerDto> Update(Guid id, UpsertPlayerRequest request, CancellationToken ct) => _players.UpdateAsync(id, request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _players.DeleteAsync(id, ct);
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("api/tournaments")]
public class TournamentsController : ControllerBase
{
    private readonly TournamentService _tournaments;

    public TournamentsController(TournamentService tournaments) => _tournaments = tournaments;

    [HttpGet]
    public Task<Page<TournamentListItemDto>> List([FromQuery] string? search, [FromQuery] TournamentStatus? status, [FromQuery] Discipline? discipline, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        _tournaments.ListAsync(new TournamentQuery(search, status, discipline, page, pageSize), ct);

    [HttpGet("{id:guid}")]
    public Task<TournamentDto> Get(Guid id, CancellationToken ct) => _tournaments.GetAsync(id, ct);

    [HttpGet("{id:guid}/activity")]
    public Task<IReadOnlyList<AuditDto>> Activity(Guid id, CancellationToken ct) => _tournaments.ActivityAsync(id, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost]
    public Task<TournamentDto> Create(UpsertTournamentRequest request, CancellationToken ct) =>
        _tournaments.CreateAsync(request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPut("{id:guid}")]
    public Task<TournamentDto> Update(Guid id, UpsertTournamentRequest request, CancellationToken ct) =>
        _tournaments.UpdateAsync(id, request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("{id:guid}/status")]
    public Task<TournamentDto> Status(Guid id, ChangeStatusRequest request, CancellationToken ct) =>
        _tournaments.ChangeStatusAsync(id, request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("{id:guid}/restore")]
    public Task<TournamentDto> Restore(Guid id, [FromQuery] long version, CancellationToken ct) =>
        _tournaments.RestoreAsync(id, version, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("{id:guid}/duplicate")]
    public Task<TournamentDto> Duplicate(Guid id, DuplicateTournamentRequest request, CancellationToken ct) =>
        _tournaments.DuplicateAsync(id, request, ct);
}

[ApiController]
[Authorize]
[Route("api/tournaments/{tournamentId:guid}/registrations")]
public class RegistrationsController : ControllerBase
{
    private readonly RegistrationService _registrations;

    public RegistrationsController(RegistrationService registrations) => _registrations = registrations;

    [HttpGet]
    public Task<IReadOnlyList<RegistrationDto>> List(Guid tournamentId, [FromQuery] RegistrationStatus? status, [FromQuery] string? search, CancellationToken ct) =>
        _registrations.ListAsync(tournamentId, new RegistrationQuery(status, search), ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost]
    public Task<RegistrationDto> Add(Guid tournamentId, CreateRegistrationRequest request, CancellationToken ct) =>
        _registrations.AddAsync(tournamentId, request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("confirm")]
    public Task<BulkConfirmResult> ConfirmMany(Guid tournamentId, BulkIdsRequest request, CancellationToken ct) =>
        _registrations.ConfirmManyAsync(tournamentId, request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("{id:guid}/confirm")]
    public Task<RegistrationDto> Confirm(Guid tournamentId, Guid id, CancellationToken ct) =>
        _registrations.ConfirmAsync(tournamentId, id, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("{id:guid}/reject")]
    public Task<RegistrationDto> Reject(Guid tournamentId, Guid id, CancellationToken ct) =>
        _registrations.RejectAsync(tournamentId, id, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("{id:guid}/cancel")]
    public Task<RegistrationDto> Cancel(Guid tournamentId, Guid id, CancellationToken ct) =>
        _registrations.CancelAsync(tournamentId, id, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("{id:guid}/pay")]
    public Task<RegistrationDto> Pay(Guid tournamentId, Guid id, CancellationToken ct) =>
        _registrations.MarkPaidAsync(tournamentId, id, ct);
}

[ApiController]
[AllowAnonymous]
[Route("api/public/tournaments")]
public class PublicTournamentsController : ControllerBase
{
    private readonly TournamentService _tournaments;
    private readonly RegistrationService _registrations;

    public PublicTournamentsController(TournamentService tournaments, RegistrationService registrations)
    {
        _tournaments = tournaments;
        _registrations = registrations;
    }

    [HttpGet]
    public Task<IReadOnlyList<PublicTournamentDto>> List(CancellationToken ct) => _tournaments.PublicListAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<PublicTournamentDto> Get(Guid id, CancellationToken ct) => _tournaments.PublicGetAsync(id, ct);

    [HttpPost("{id:guid}/register")]
    public Task<RegistrationDto> Register(Guid id, PublicRegisterRequest request, CancellationToken ct) =>
        _registrations.PublicRegisterAsync(id, request, ct);

    [HttpGet("{id:guid}/matches")]
    public Task<IReadOnlyList<MatchDto>> Matches(Guid id, [FromServices] MatchService matches, CancellationToken ct) =>
        matches.ListAsync(id, true, ct);

    [HttpGet("{id:guid}/standings")]
    public Task<IReadOnlyList<StandingRowDto>> Standings(Guid id, [FromServices] MatchService matches, CancellationToken ct) =>
        matches.StandingsAsync(id, true, ct);
}

[ApiController]
[AllowAnonymous]
[Route("api/public")]
public class PublicSiteController : ControllerBase
{
    private readonly PublicSiteService _site;

    public PublicSiteController(PublicSiteService site) => _site = site;

    [HttpGet("overview")]
    public Task<PublicOverviewDto> Overview(CancellationToken ct) => _site.OverviewAsync(ct);

    [HttpGet("schedule")]
    public Task<IReadOnlyList<PublicScheduleItemDto>> Schedule(CancellationToken ct) => _site.ScheduleAsync(ct);

    [HttpGet("score-rules")]
    public Task<IReadOnlyList<RankScoreRuleDto>> ScoreRules([FromServices] RankConfigService ranks, CancellationToken ct) =>
        ranks.ListScoreRulesAsync(ct);

    [HttpGet("clubs")]
    public Task<IReadOnlyList<PublicClubCardDto>> Clubs(CancellationToken ct) => _site.ClubsAsync(ct);

    [HttpGet("clubs/{id:guid}")]
    public Task<PublicClubDetailDto> Club(Guid id, CancellationToken ct) => _site.ClubAsync(id, ct);
}

[ApiController]
[AllowAnonymous]
[Route("api/public/players")]
public class PublicPlayersController : ControllerBase
{
    private readonly MatchService _matches;

    public PublicPlayersController(MatchService matches) => _matches = matches;

    [HttpGet]
    public Task<IReadOnlyList<PublicPlayerRatingDto>> List([FromServices] PublicSiteService site, CancellationToken ct) =>
        site.RatingsAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<PublicPlayerDetailDto> Get(Guid id, [FromServices] PublicSiteService site, CancellationToken ct) =>
        site.PlayerAsync(id, ct);
}

[ApiController]
[Authorize]
[Route("api/tournaments/{tournamentId:guid}/matches")]
public class MatchesController : ControllerBase
{
    private readonly MatchService _matches;

    public MatchesController(MatchService matches) => _matches = matches;

    [HttpGet]
    public Task<IReadOnlyList<MatchDto>> List(Guid tournamentId, CancellationToken ct) =>
        _matches.ListAsync(tournamentId, false, ct);

    [HttpGet("standings")]
    public Task<IReadOnlyList<StandingRowDto>> Standings(Guid tournamentId, CancellationToken ct) =>
        _matches.StandingsAsync(tournamentId, false, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin},{RoleCodes.Referee}")]
    [HttpPost]
    public Task<MatchDto> Create(Guid tournamentId, CreateMatchRequest request, CancellationToken ct) =>
        _matches.CreateAsync(tournamentId, request, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin}")]
    [HttpPost("round-robin")]
    public Task<IReadOnlyList<MatchDto>> RoundRobin(Guid tournamentId, CancellationToken ct) =>
        _matches.GenerateRoundRobinAsync(tournamentId, ct);

    [Authorize(Roles = $"{RoleCodes.SuperAdmin},{RoleCodes.TournamentAdmin},{RoleCodes.Referee}")]
    [HttpPost("{matchId:guid}/result")]
    public Task<MatchDto> Result(Guid tournamentId, Guid matchId, RecordMatchRequest request, CancellationToken ct) =>
        _matches.RecordAsync(tournamentId, matchId, request, ct);
}

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly NotificationService _notifications;

    public NotificationsController(NotificationService notifications) => _notifications = notifications;

    [HttpGet]
    public Task<IReadOnlyList<NotificationDto>> List([FromQuery] Guid? playerId, [FromQuery] bool unreadOnly, CancellationToken ct) =>
        _notifications.ListAsync(playerId, unreadOnly, ct);

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct)
    {
        await _notifications.MarkReadAsync(id, ct);
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly DashboardService _dashboard;

    public DashboardController(DashboardService dashboard) => _dashboard = dashboard;

    [HttpGet]
    public Task<DashboardDto> Get(CancellationToken ct) => _dashboard.GetAsync(ct);
}
