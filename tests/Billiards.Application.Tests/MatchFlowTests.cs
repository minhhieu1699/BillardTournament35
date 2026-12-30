using Billiards.Application;
using Billiards.Domain;
using Billiards.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application.Tests;

public class MatchFlowTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly BilliardsDbContext _db;
    private readonly PlayerService _players;
    private readonly TournamentService _tournaments;
    private readonly RegistrationService _registrations;
    private readonly MatchService _matches;

    public MatchFlowTests()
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
        _matches = new MatchService(_db, audit, ranks);
    }

    [Fact]
    public async Task Recording_a_race_updates_table_points_and_personal_rating()
    {
        var tournament = await _tournaments.CreateAsync(Sample(), CancellationToken.None);
        tournament = await _tournaments.ChangeStatusAsync(tournament.Id, new ChangeStatusRequest(TournamentStatus.RegistrationOpen, tournament.Version), CancellationToken.None);
        var winnerId = await CreatePlayer("Nguyễn Thắng", "0902000001");
        var loserId = await CreatePlayer("Trần Thua", "0902000002");
        await _registrations.AddAsync(tournament.Id, new CreateRegistrationRequest(winnerId, true), CancellationToken.None);
        await _registrations.AddAsync(tournament.Id, new CreateRegistrationRequest(loserId, true), CancellationToken.None);
        tournament = await _tournaments.ChangeStatusAsync(tournament.Id, new ChangeStatusRequest(TournamentStatus.RegistrationClosed, tournament.Version), CancellationToken.None);
        tournament = await _tournaments.ChangeStatusAsync(tournament.Id, new ChangeStatusRequest(TournamentStatus.InProgress, tournament.Version), CancellationToken.None);

        var generated = await _matches.GenerateRoundRobinAsync(tournament.Id, CancellationToken.None);
        var match = Assert.Single(generated);
        var recorded = await _matches.RecordAsync(tournament.Id, match.Id, new RecordMatchRequest(7, 4, false, null, match.Version), CancellationToken.None);

        Assert.Equal(MatchStatus.Completed, recorded.Status);
        Assert.Equal(winnerId, recorded.WinnerPlayerId);
        Assert.Equal(8m, Math.Abs(recorded.RatingDeltaA));
        Assert.Equal(-recorded.RatingDeltaA, recorded.RatingDeltaB);
        Assert.Equal(ScoreRanks.D, recorded.PlayerARank);
        Assert.Equal(ScoreRanks.D, recorded.PlayerBRank);
        Assert.Equal(RankScoreRelations.Same, recorded.RankRelation);
        Assert.Equal(0, recorded.RankGap);

        var standings = await _matches.StandingsAsync(tournament.Id, false, CancellationToken.None);
        Assert.Equal(recorded.WinnerPlayerId, standings[0].PlayerId);
        Assert.Equal(2, standings[0].TablePoints);
        Assert.Equal(0, standings[1].TablePoints);

        var winner = await _players.GetAsync(recorded.WinnerPlayerId!.Value, CancellationToken.None);
        var loserIdActual = recorded.WinnerPlayerId == winnerId ? loserId : winnerId;
        var loser = await _players.GetAsync(loserIdActual, CancellationToken.None);
        Assert.True(winner.Rating > 1400m);
        Assert.True(loser.Rating < 1400m);
        Assert.Equal(2800m, winner.Rating + loser.Rating);
    }

    [Fact]
    public async Task Invalid_race_score_is_rejected()
    {
        var tournament = await _tournaments.CreateAsync(Sample(), CancellationToken.None);
        tournament = await _tournaments.ChangeStatusAsync(tournament.Id, new ChangeStatusRequest(TournamentStatus.RegistrationOpen, tournament.Version), CancellationToken.None);
        var first = await CreatePlayer("Lê Một", "0902000003");
        var second = await CreatePlayer("Phạm Hai", "0902000004");
        await _registrations.AddAsync(tournament.Id, new CreateRegistrationRequest(first, true), CancellationToken.None);
        await _registrations.AddAsync(tournament.Id, new CreateRegistrationRequest(second, true), CancellationToken.None);
        tournament = await _tournaments.ChangeStatusAsync(tournament.Id, new ChangeStatusRequest(TournamentStatus.RegistrationClosed, tournament.Version), CancellationToken.None);
        await _tournaments.ChangeStatusAsync(tournament.Id, new ChangeStatusRequest(TournamentStatus.InProgress, tournament.Version), CancellationToken.None);
        var match = Assert.Single(await _matches.GenerateRoundRobinAsync(tournament.Id, CancellationToken.None));

        var error = await Assert.ThrowsAsync<AppException>(() =>
            _matches.RecordAsync(tournament.Id, match.Id, new RecordMatchRequest(6, 4, false, null, match.Version), CancellationToken.None));
        Assert.Equal(400, error.StatusCode);
    }

    private async Task<Guid> CreatePlayer(string name, string phone)
    {
        var player = await _players.CreateAsync(new UpsertPlayerRequest(name, null, null, phone, null, null, RankLevels.Advanced, null, null), CancellationToken.None);
        return player.Id;
    }

    private static UpsertTournamentRequest Sample() => new(
        "RATE-1",
        "Giải tính điểm",
        null,
        "CLB Bi-a",
        "Hà Nội",
        new DateOnly(2026, 12, 20),
        new DateOnly(2026, 12, 21),
        new DateOnly(2026, 12, 18),
        8,
        Discipline.Pool9,
        TournamentFormat.RoundRobin,
        "Race đến 7.",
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
