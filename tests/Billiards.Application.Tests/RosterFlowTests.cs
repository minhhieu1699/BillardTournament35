using Billiards.Application;
using Billiards.Domain;
using Billiards.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application.Tests;

public class RosterFlowTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly BilliardsDbContext _db;
    private readonly PlayerService _players;
    private readonly TournamentService _tournaments;
    private readonly RegistrationService _registrations;

    public RosterFlowTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<BilliardsDbContext>().UseSqlite(_connection).Options;
        _db = new BilliardsDbContext(options);
        _db.Database.EnsureCreated();
        DbInitializer.SeedRanksAsync(_db).GetAwaiter().GetResult();
        var audit = new AuditRecorder(_db, new TestCurrentUser());
        var ranks = new RankConfigService(_db, audit, new UpsertRankLevelRequestValidator(), new UpsertScoreRankRequestValidator(), new UpsertRankScoreRuleRequestValidator());
        _players = new PlayerService(_db, audit, new UpsertPlayerRequestValidator(), ranks);
        _tournaments = new TournamentService(_db, audit, new UpsertTournamentRequestValidator(), new DuplicateTournamentRequestValidator());
        _registrations = new RegistrationService(
            _db,
            _players,
            audit,
            new CreateRegistrationRequestValidator(),
            new PublicRegisterRequestValidator(),
            new BulkIdsRequestValidator());
    }

    [Fact]
    public async Task Roster_respects_capacity_duplicates_and_restore()
    {
        var tournament = await _tournaments.CreateAsync(Sample("CUP-8", 2), CancellationToken.None);
        tournament = await _tournaments.ChangeStatusAsync(tournament.Id, new ChangeStatusRequest(TournamentStatus.RegistrationOpen, tournament.Version), CancellationToken.None);

        var first = await CreatePlayer("Nguyễn An", "0901000001");
        var second = await CreatePlayer("Trần Bình", "0901000002");
        var third = await CreatePlayer("Lê Chi", "0901000003");

        var a = await _registrations.AddAsync(tournament.Id, new CreateRegistrationRequest(first, true), CancellationToken.None);
        var b = await _registrations.AddAsync(tournament.Id, new CreateRegistrationRequest(second, true), CancellationToken.None);
        var waiting = await _registrations.AddAsync(tournament.Id, new CreateRegistrationRequest(third, true), CancellationToken.None);

        Assert.Equal(RegistrationStatus.Confirmed, a.Status);
        Assert.Equal(RegistrationStatus.Confirmed, b.Status);
        Assert.Equal(RegistrationStatus.Waitlisted, waiting.Status);

        var duplicate = await Assert.ThrowsAsync<AppException>(() =>
            _registrations.AddAsync(tournament.Id, new CreateRegistrationRequest(first, false), CancellationToken.None));
        Assert.Equal(409, duplicate.StatusCode);

        var blocked = await Assert.ThrowsAsync<AppException>(() =>
            _registrations.ConfirmAsync(tournament.Id, waiting.Id, CancellationToken.None));
        Assert.Equal(400, blocked.StatusCode);

        await _registrations.CancelAsync(tournament.Id, a.Id, CancellationToken.None);
        var promoted = await _registrations.ConfirmAsync(tournament.Id, waiting.Id, CancellationToken.None);
        Assert.Equal(RegistrationStatus.Confirmed, promoted.Status);

        var fresh = await _tournaments.GetAsync(tournament.Id, CancellationToken.None);
        var notEnough = await _tournaments.CreateAsync(Sample("CUP-1", 8), CancellationToken.None);
        notEnough = await _tournaments.ChangeStatusAsync(notEnough.Id, new ChangeStatusRequest(TournamentStatus.RegistrationOpen, notEnough.Version), CancellationToken.None);
        notEnough = await _tournaments.ChangeStatusAsync(notEnough.Id, new ChangeStatusRequest(TournamentStatus.RegistrationClosed, notEnough.Version), CancellationToken.None);
        var cannotStart = await Assert.ThrowsAsync<AppException>(() =>
            _tournaments.ChangeStatusAsync(notEnough.Id, new ChangeStatusRequest(TournamentStatus.InProgress, notEnough.Version), CancellationToken.None));
        Assert.Equal(400, cannotStart.StatusCode);

        var cancelled = await _tournaments.ChangeStatusAsync(fresh.Id, new ChangeStatusRequest(TournamentStatus.Cancelled, fresh.Version), CancellationToken.None);
        Assert.Equal(TournamentStatus.Cancelled, cancelled.Status);
        var restored = await _tournaments.RestoreAsync(fresh.Id, cancelled.Version, CancellationToken.None);
        Assert.Equal(TournamentStatus.RegistrationOpen, restored.Status);

        var copy = await _tournaments.DuplicateAsync(fresh.Id, new DuplicateTournamentRequest("CUP-8B", "Cúp bản sao"), CancellationToken.None);
        Assert.Equal(TournamentStatus.Draft, copy.Status);
        Assert.Empty(await _registrations.ListAsync(copy.Id, new RegistrationQuery(null, null), CancellationToken.None));

        var stale = await Assert.ThrowsAsync<AppException>(() =>
            _tournaments.UpdateAsync(copy.Id, Sample("CUP-8B", 8) with { Version = 99, Name = "Đổi tên" }, CancellationToken.None));
        Assert.Equal(409, stale.StatusCode);
    }

    [Fact]
    public async Task Public_registration_reuses_the_same_phone_and_enters_the_waitlist()
    {
        var tournament = await _tournaments.CreateAsync(Sample("OPEN-2", 2), CancellationToken.None);
        await _tournaments.ChangeStatusAsync(tournament.Id, new ChangeStatusRequest(TournamentStatus.RegistrationOpen, tournament.Version), CancellationToken.None);

        var first = await _registrations.PublicRegisterAsync(tournament.Id, new PublicRegisterRequest("Phạm Dũng", "+84 91 222 3344", "CLB Sông Hàn", null, null), CancellationToken.None);
        var again = await Assert.ThrowsAsync<AppException>(() =>
            _registrations.PublicRegisterAsync(tournament.Id, new PublicRegisterRequest("Phạm Dũng", "0912223344", null, null, null), CancellationToken.None));
        await _registrations.ConfirmAsync(tournament.Id, first.Id, CancellationToken.None);
        var filler = await CreatePlayer("Trần Ghế", "0901888777");
        await _registrations.AddAsync(tournament.Id, new CreateRegistrationRequest(filler, true), CancellationToken.None);
        var second = await _registrations.PublicRegisterAsync(tournament.Id, new PublicRegisterRequest("Ngô Em", "0913334455", "CLB Sông Hàn", null, null), CancellationToken.None);

        Assert.Equal(RegistrationStatus.Pending, first.Status);
        Assert.Equal(409, again.StatusCode);
        Assert.Equal(RegistrationStatus.Waitlisted, second.Status);
        Assert.Equal(3, await _db.Players.CountAsync());
        Assert.Equal(1, await _db.Clubs.CountAsync());
    }

    [Fact]
    public async Task Closed_tournament_rejects_structural_edits_and_a_player_with_history_cannot_be_deleted()
    {
        var tournament = await _tournaments.CreateAsync(Sample("LOCK-1", 8), CancellationToken.None);
        tournament = await _tournaments.ChangeStatusAsync(tournament.Id, new ChangeStatusRequest(TournamentStatus.RegistrationOpen, tournament.Version), CancellationToken.None);
        tournament = await _tournaments.ChangeStatusAsync(tournament.Id, new ChangeStatusRequest(TournamentStatus.RegistrationClosed, tournament.Version), CancellationToken.None);
        var playerId = await CreatePlayer("Võ Phong", "0901555666");
        await _registrations.AddAsync(tournament.Id, new CreateRegistrationRequest(playerId, true), CancellationToken.None);

        var changed = Sample("LOCK-1", 8) with
        {
            Version = tournament.Version,
            Format = TournamentFormat.RoundRobin
        };
        var locked = await Assert.ThrowsAsync<AppException>(() => _tournaments.UpdateAsync(tournament.Id, changed, CancellationToken.None));
        Assert.Equal(400, locked.StatusCode);

        var blockedDelete = await Assert.ThrowsAsync<AppException>(() => _players.DeleteAsync(playerId, CancellationToken.None));
        Assert.Equal(409, blockedDelete.StatusCode);
    }

    private async Task<Guid> CreatePlayer(string name, string phone)
    {
        var player = await _players.CreateAsync(new UpsertPlayerRequest(name, null, null, phone, null, null, RankLevels.Advanced, null, null), CancellationToken.None);
        return player.Id;
    }

    private static UpsertTournamentRequest Sample(string code, int max) => new(
        code,
        "Giải " + code,
        null,
        "CLB Bi-a",
        "Hà Nội",
        new DateOnly(2026, 12, 20),
        new DateOnly(2026, 12, 21),
        new DateOnly(2026, 12, 18),
        max,
        Discipline.Pool9,
        TournamentFormat.SingleElimination,
        "Race theo luật giải.",
        null,
        false,
        true,
        new RulesInput(WinCondition.RaceTo, 7, false, 2, 2, 1, 0, ForfeitOutcome.OpponentWins, ForfeitOutcome.OpponentWins, null),
        null);

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private sealed class TestCurrentUser : ICurrentUser
    {
        public Guid? UserId { get; } = Guid.NewGuid();
    }
}
