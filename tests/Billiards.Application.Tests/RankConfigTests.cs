using Billiards.Application;
using Billiards.Domain;
using Billiards.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application.Tests;

public class RankConfigTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly BilliardsDbContext _db;
    private readonly RankConfigService _ranks;
    private readonly PlayerService _players;
    private readonly MatchService _matches;

    public RankConfigTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<BilliardsDbContext>().UseSqlite(_connection).Options;
        _db = new BilliardsDbContext(options);
        _db.Database.EnsureCreated();
        DbInitializer.SeedRanksAsync(_db).GetAwaiter().GetResult();
        var audit = new AuditRecorder(_db, new TestCurrentUser());
        _ranks = new RankConfigService(_db, audit, new UpsertRankLevelRequestValidator(), new UpsertScoreRankRequestValidator(), new UpsertRankScoreRuleRequestValidator());
        _players = new PlayerService(_db, audit, new UpsertPlayerRequestValidator(), _ranks);
        _matches = new MatchService(_db, audit, _ranks);
    }

    [Fact]
    public async Task Changing_a_rank_threshold_recalculates_player_ranks()
    {
        var player = await _players.CreateAsync(new UpsertPlayerRequest("Nguyễn An", null, null, "0903000001", null, null, RankLevels.Beginner, null, null), CancellationToken.None);
        Assert.Equal(ScoreRanks.H, player.ScoreRank);

        var ranks = await _ranks.ListRanksAsync(CancellationToken.None);
        var rankG = ranks.Single(x => x.Code == ScoreRanks.G);
        await _ranks.UpdateRankAsync(rankG.Id, new UpsertScoreRankRequest(rankG.Code, rankG.Name, 600m, rankG.SortOrder), CancellationToken.None);

        var updated = await _players.GetAsync(player.Id, CancellationToken.None);
        Assert.Equal(ScoreRanks.G, updated.ScoreRank);
    }

    [Fact]
    public async Task Changing_seed_updates_unplayed_players_of_that_level()
    {
        var player = await _players.CreateAsync(new UpsertPlayerRequest("Trần Bình", null, null, "0903000002", null, null, RankLevels.Advanced, null, null), CancellationToken.None);
        var levels = await _ranks.ListLevelsAsync(CancellationToken.None);
        var advanced = levels.Single(x => x.Code == RankLevels.Advanced);
        await _ranks.UpdateLevelAsync(advanced.Id, new UpsertRankLevelRequest(advanced.Code, advanced.Name, 1500m, advanced.SortOrder), CancellationToken.None);

        var updated = await _players.GetAsync(player.Id, CancellationToken.None);
        Assert.Equal(1500m, updated.Rating);
        Assert.Equal(ScoreRanks.C, updated.ScoreRank);
    }

    [Fact]
    public async Task Changing_a_score_rule_recalculates_match_ratings()
    {
        var rules = await _ranks.ListScoreRulesAsync(CancellationToken.None);
        var same = rules.Single(x => x.Relation == RankScoreRelations.Same);
        await _ranks.UpdateScoreRuleAsync(same.Id, new UpsertRankScoreRuleRequest(same.Relation, same.RankGap, 11m, -11m), CancellationToken.None);
        await _matches.RebuildRatingsAsync(CancellationToken.None);

        var updated = (await _ranks.ListScoreRulesAsync(CancellationToken.None)).Single(x => x.Id == same.Id);
        Assert.Equal(11m, updated.WinnerPoints);
        Assert.Equal(-11m, updated.LoserPoints);
    }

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
