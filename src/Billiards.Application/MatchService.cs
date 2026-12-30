using Billiards.Domain;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class MatchService
{
    private readonly IAppDbContext _db;
    private readonly AuditRecorder _audit;
    private readonly RankConfigService _ranks;

    public MatchService(IAppDbContext db, AuditRecorder audit, RankConfigService ranks)
    {
        _db = db;
        _audit = audit;
        _ranks = ranks;
    }

    public async Task<IReadOnlyList<MatchDto>> ListAsync(Guid tournamentId, bool publicOnly, CancellationToken ct)
    {
        var tournament = await LoadTournamentAsync(tournamentId, publicOnly, ct);
        var matches = await _db.Matches
            .Where(m => m.TournamentId == tournament.Id)
            .Include(m => m.PlayerA)
            .Include(m => m.PlayerB)
            .OrderBy(m => m.RoundNumber)
            .ThenBy(m => m.CreatedAt)
            .ToListAsync(ct);
        var bands = await _ranks.BandsAsync(ct);
        return matches.Select(match => Map(match, bands)).ToList();
    }

    public async Task<IReadOnlyList<StandingRowDto>> StandingsAsync(Guid tournamentId, bool publicOnly, CancellationToken ct)
    {
        var tournament = await LoadTournamentAsync(tournamentId, publicOnly, ct);
        var rules = tournament.Rules ?? throw new AppException(400, "Giải chưa có luật.");
        var players = await _db.Registrations
            .Where(r => r.TournamentId == tournamentId && (r.Status == RegistrationStatus.Confirmed || r.Status == RegistrationStatus.Paid))
            .Select(r => r.Player)
            .ToListAsync(ct);
        var matches = await _db.Matches
            .Where(m => m.TournamentId == tournamentId && (m.Status == MatchStatus.Completed || (m.Status == MatchStatus.Walkover && m.WinnerPlayerId != null)))
            .ToListAsync(ct);

        var rows = players.Select(player =>
        {
            var played = matches.Where(m => m.PlayerAId == player.Id || m.PlayerBId == player.Id).ToList();
            var wins = played.Count(m => m.WinnerPlayerId == player.Id);
            var draws = played.Count(m => m.IsDraw);
            var losses = played.Count - wins - draws;
            var framesWon = played.Sum(m => m.PlayerAId == player.Id ? m.ScoreA : m.ScoreB);
            var framesLost = played.Sum(m => m.PlayerAId == player.Id ? m.ScoreB : m.ScoreA);
            var points = wins * rules.WinPoints + draws * rules.DrawPoints + losses * rules.LossPoints;
            var ratingDelta = played.Sum(m => m.PlayerAId == player.Id ? m.RatingDeltaA : m.RatingDeltaB);
            return new StandingRowDto(0, player.Id, player.Code, player.FullName, player.ScoreRank, player.Rating, played.Count, wins, losses, draws, framesWon, framesLost, framesWon - framesLost, points, ratingDelta);
        }).ToList();

        var criteria = ServiceSupport.DeserializeCriteria(rules.RankingCriteria);

        rows.Sort((left, right) => Compare(left, right, criteria, matches));
        return rows.Select((row, index) => row with { Place = index + 1 }).ToList();
    }

    public async Task<MatchDto> CreateAsync(Guid tournamentId, CreateMatchRequest request, CancellationToken ct)
    {
        var tournament = await LoadTournamentAsync(tournamentId, false, ct);
        EnsurePlayable(tournament);
        if (request.PlayerAId == request.PlayerBId)
            throw new AppException(400, "Một trận cần hai cơ thủ khác nhau.");
        await EnsureEntrantAsync(tournamentId, request.PlayerAId, ct);
        await EnsureEntrantAsync(tournamentId, request.PlayerBId, ct);

        var match = new Match
        {
            Id = Guid.NewGuid(),
            TournamentId = tournamentId,
            PlayerAId = request.PlayerAId,
            PlayerBId = request.PlayerBId,
            RoundNumber = request.RoundNumber < 1 ? 1 : request.RoundNumber,
            TableName = string.IsNullOrWhiteSpace(request.TableName) ? null : request.TableName.Trim(),
            Status = MatchStatus.Scheduled,
            CreatedAt = DateTime.UtcNow
        };
        _db.Matches.Add(match);
        _audit.Add("match.create", "Match", match.Id, tournamentId, "Thêm trận đấu.");
        await _db.SaveChangesAsync(ct);
        return await GetAsync(match.Id, ct);
    }

    public async Task<IReadOnlyList<MatchDto>> GenerateRoundRobinAsync(Guid tournamentId, CancellationToken ct)
    {
        var tournament = await LoadTournamentAsync(tournamentId, false, ct);
        EnsurePlayable(tournament);
        if (await _db.Matches.AnyAsync(m => m.TournamentId == tournamentId, ct))
            throw new AppException(409, "Giải đã có trận. Xóa hoặc nhập tiếp trên lịch hiện có.");

        var playerIds = await _db.Registrations
            .Where(r => r.TournamentId == tournamentId && (r.Status == RegistrationStatus.Confirmed || r.Status == RegistrationStatus.Paid))
            .OrderBy(r => r.Player.FullName)
            .Select(r => r.PlayerId)
            .ToListAsync(ct);
        if (playerIds.Count < 2)
            throw new AppException(400, "Cần ít nhất 2 cơ thủ đã xác nhận.");

        var round = 1;
        for (var i = 0; i < playerIds.Count; i++)
        {
            for (var j = i + 1; j < playerIds.Count; j++)
            {
                _db.Matches.Add(new Match
                {
                    Id = Guid.NewGuid(),
                    TournamentId = tournamentId,
                    PlayerAId = playerIds[i],
                    PlayerBId = playerIds[j],
                    RoundNumber = round++,
                    Status = MatchStatus.Scheduled,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        _audit.Add("match.generate", "Tournament", tournamentId, tournamentId, $"Tạo lịch vòng tròn {playerIds.Count} cơ thủ.");
        await _db.SaveChangesAsync(ct);
        return await ListAsync(tournamentId, false, ct);
    }

    public async Task<MatchDto> RecordAsync(Guid tournamentId, Guid matchId, RecordMatchRequest request, CancellationToken ct)
    {
        var tournament = await LoadTournamentAsync(tournamentId, false, ct);
        EnsurePlayable(tournament);
        var match = await _db.Matches.FirstOrDefaultAsync(m => m.Id == matchId && m.TournamentId == tournamentId, ct)
            ?? throw new AppException(404, "Không tìm thấy trận đấu.");
        ServiceSupport.EnsureVersion(match.Version, request.Version);
        var rules = tournament.Rules ?? throw new AppException(400, "Giải chưa có luật.");

        if (request.Walkover)
        {
            if (request.WinnerPlayerId != match.PlayerAId && request.WinnerPlayerId != match.PlayerBId)
                throw new AppException(400, "Chọn cơ thủ được xử thắng khi đối thủ bỏ cuộc.");
            if (rules.ForfeitOutcome == ForfeitOutcome.MatchVoid)
            {
                match.Status = MatchStatus.Walkover;
                match.ScoreA = 0;
                match.ScoreB = 0;
                match.WinnerPlayerId = null;
                match.IsDraw = false;
            }
            else
            {
                match.Status = MatchStatus.Walkover;
                match.WinnerPlayerId = request.WinnerPlayerId;
                match.IsDraw = false;
                match.ScoreA = request.WinnerPlayerId == match.PlayerAId ? rules.TargetValue : 0;
                match.ScoreB = request.WinnerPlayerId == match.PlayerBId ? rules.TargetValue : 0;
            }
        }
        else
        {
            try
            {
                RatingPolicy.EnsureScore(rules.WinCondition, rules.TargetValue, rules.AllowDraw, request.ScoreA, request.ScoreB);
            }
            catch (InvalidOperationException ex)
            {
                throw new AppException(400, ex.Message);
            }

            match.Status = MatchStatus.Completed;
            match.ScoreA = request.ScoreA;
            match.ScoreB = request.ScoreB;
            match.IsDraw = request.ScoreA == request.ScoreB;
            match.WinnerPlayerId = match.IsDraw ? null : request.ScoreA > request.ScoreB ? match.PlayerAId : match.PlayerBId;
        }

        match.PlayedAt = DateTime.UtcNow;
        match.Version++;
        _audit.Add("match.result", "Match", match.Id, tournamentId, $"Nhập kết quả {match.ScoreA}-{match.ScoreB}.");
        await _db.SaveChangesAsync(ct);
        await RebuildRatingsAsync(ct);
        return await GetAsync(match.Id, ct);
    }

    public async Task<IReadOnlyList<RatingHistoryDto>> PlayerHistoryAsync(Guid playerId, CancellationToken ct)
    {
        if (!await _db.Players.AnyAsync(p => p.Id == playerId, ct))
            throw new AppException(404, "Không tìm thấy cơ thủ.");

        return await _db.RatingChanges
            .Where(c => c.PlayerId == playerId)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new RatingHistoryDto(
                c.MatchId,
                c.TournamentId,
                c.Match.Tournament.Name,
                c.Match.PlayedAt ?? c.CreatedAt,
                c.Match.PlayerAId == playerId ? c.Match.PlayerB.FullName : c.Match.PlayerA.FullName,
                c.Match.PlayerAId == playerId ? c.Match.ScoreA : c.Match.ScoreB,
                c.Match.PlayerAId == playerId ? c.Match.ScoreB : c.Match.ScoreA,
                c.RatingBefore,
                c.Delta,
                c.RatingAfter,
                c.RankBefore,
                c.RankAfter))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PublicPlayerRatingDto>> PublicRatingsAsync(CancellationToken ct)
    {
        var played = await _db.RatingChanges.GroupBy(c => c.PlayerId)
            .Select(g => new { PlayerId = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        var counts = played.ToDictionary(x => x.PlayerId, x => x.Count);
        var players = await _db.Players
            .OrderByDescending(p => p.Rating)
            .ThenBy(p => p.FullName)
            .Select(p => new { p.Id, p.Code, p.FullName, ClubName = p.Club != null ? p.Club.Name : null, p.ScoreRank, p.Rating })
            .ToListAsync(ct);
        return players.Select(p => new PublicPlayerRatingDto(
            p.Id, p.Code, p.FullName, p.ClubName, p.ScoreRank, p.Rating, counts.GetValueOrDefault(p.Id), 0)).ToList();
    }

    public async Task RebuildRatingsAsync(CancellationToken ct)
    {
        var bands = await _ranks.BandsAsync(ct);
        var rules = await _ranks.ScoreRulesAsync(ct);
        var players = await _db.Players.ToListAsync(ct);
        foreach (var player in players)
        {
            if (player.RatingSeed == 0)
                player.RatingSeed = await _ranks.SeedAsync(player.RankLevel, ct);
            player.Rating = player.RatingSeed;
            player.ScoreRank = RatingPolicy.RankOf(player.Rating, bands);
        }

        var existing = await _db.RatingChanges.ToListAsync(ct);
        _db.RatingChanges.RemoveRange(existing);

        var matches = await _db.Matches
            .Where(m => m.Status == MatchStatus.Completed && !m.IsDraw)
            .OrderBy(m => m.PlayedAt)
            .ThenBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .ToListAsync(ct);

        var byId = players.ToDictionary(p => p.Id);
        foreach (var match in matches)
        {
            var a = byId[match.PlayerAId];
            var b = byId[match.PlayerBId];
            match.RatingBeforeA = a.Rating;
            match.RatingBeforeB = b.Rating;
            match.RankBeforeA = a.ScoreRank;
            match.RankBeforeB = b.ScoreRank;
            var aWon = match.WinnerPlayerId == a.Id;
            var winner = aWon ? a : b;
            var loser = aWon ? b : a;
            var ranked = RatingPolicy.ScoreByRank(winner.ScoreRank, loser.ScoreRank, rules, bands);
            decimal winnerDelta;
            decimal loserDelta;
            if (ranked is { } scored)
            {
                winnerDelta = scored.WinnerPoints;
                loserDelta = scored.LoserPoints;
            }
            else
            {
                winnerDelta = RatingPolicy.WinnerDelta(
                    winner.Rating,
                    loser.Rating,
                    aWon ? match.ScoreA : match.ScoreB,
                    aWon ? match.ScoreB : match.ScoreA);
                loserDelta = -winnerDelta;
            }
            match.RatingDeltaA = aWon ? winnerDelta : loserDelta;
            match.RatingDeltaB = aWon ? loserDelta : winnerDelta;
            if (match.TableName is not null && System.Text.RegularExpressions.Regex.IsMatch(match.TableName, @"^Chấp \d+ bi$"))
                match.TableName = $"Chấp {RatingPolicy.SuggestedFrameHandicap(a.ScoreRank, b.ScoreRank, bands)} bi";
            Apply(a, match, match.RatingDeltaA, bands);
            Apply(b, match, match.RatingDeltaB, bands);
        }

        foreach (var match in await _db.Matches.Where(m => m.Status != MatchStatus.Completed || m.IsDraw).ToListAsync(ct))
        {
            match.RatingDeltaA = 0;
            match.RatingDeltaB = 0;
            match.RankBeforeA = null;
            match.RankBeforeB = null;
        }

        await _db.SaveChangesAsync(ct);
    }

    private void Apply(Player player, Match match, decimal delta, IReadOnlyList<ScoreRankBand> bands)
    {
        var before = player.Rating;
        var rankBefore = player.ScoreRank;
        player.Rating = Math.Round(before + delta, 1, MidpointRounding.AwayFromZero);
        player.ScoreRank = RatingPolicy.RankOf(player.Rating, bands);
        _db.RatingChanges.Add(new RatingChange
        {
            Id = Guid.NewGuid(),
            MatchId = match.Id,
            PlayerId = player.Id,
            TournamentId = match.TournamentId,
            RatingBefore = before,
            Delta = delta,
            RatingAfter = player.Rating,
            RankBefore = rankBefore,
            RankAfter = player.ScoreRank,
            CreatedAt = match.PlayedAt ?? DateTime.UtcNow
        });
    }

    private async Task<MatchDto> GetAsync(Guid id, CancellationToken ct)
    {
        var match = await _db.Matches.Include(m => m.PlayerA).Include(m => m.PlayerB).FirstAsync(m => m.Id == id, ct);
        return Map(match, await _ranks.BandsAsync(ct));
    }

    private async Task<Tournament> LoadTournamentAsync(Guid id, bool publicOnly, CancellationToken ct)
    {
        var tournament = await _db.Tournaments.Include(t => t.Rules).FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy giải.");
        if (publicOnly && !tournament.IsPublic)
            throw new AppException(404, "Không tìm thấy giải.");
        return tournament;
    }

    private static void EnsurePlayable(Tournament tournament)
    {
        if (tournament.Status != TournamentStatus.InProgress)
            throw new AppException(400, "Chỉ nhập trận khi giải đang thi đấu.");
    }

    private async Task EnsureEntrantAsync(Guid tournamentId, Guid playerId, CancellationToken ct)
    {
        var ok = await _db.Registrations.AnyAsync(r =>
            r.TournamentId == tournamentId
            && r.PlayerId == playerId
            && (r.Status == RegistrationStatus.Confirmed || r.Status == RegistrationStatus.Paid), ct);
        if (!ok)
            throw new AppException(400, "Cơ thủ chưa có suất chính thức trong giải.");
    }

    private static int Compare(StandingRowDto left, StandingRowDto right, string[] criteria, List<Match> matches)
    {
        foreach (var criterion in criteria)
        {
            var diff = criterion switch
            {
                "Points" => right.TablePoints.CompareTo(left.TablePoints),
                "Wins" => right.Wins.CompareTo(left.Wins),
                "Losses" => left.Losses.CompareTo(right.Losses),
                "Draws" => right.Draws.CompareTo(left.Draws),
                "FrameDifference" => right.FrameDifference.CompareTo(left.FrameDifference),
                "FramesWon" => right.FramesWon.CompareTo(left.FramesWon),
                "FramesLost" => left.FramesLost.CompareTo(right.FramesLost),
                "HeadToHead" => HeadToHead(left.PlayerId, right.PlayerId, matches),
                _ => 0
            };
            if (diff != 0)
                return diff;
        }
        return string.Compare(left.PlayerName, right.PlayerName, StringComparison.OrdinalIgnoreCase);
    }

    private static int HeadToHead(Guid left, Guid right, List<Match> matches)
    {
        var games = matches.Where(m =>
            (m.PlayerAId == left && m.PlayerBId == right) || (m.PlayerAId == right && m.PlayerBId == left));
        var leftWins = games.Count(m => m.WinnerPlayerId == left);
        var rightWins = games.Count(m => m.WinnerPlayerId == right);
        return rightWins.CompareTo(leftWins);
    }

    private static MatchDto Map(Match match, IReadOnlyList<ScoreRankBand> bands)
    {
        var played = match.Status == MatchStatus.Completed || match.Status == MatchStatus.Walkover;
        var rankA = played && !string.IsNullOrWhiteSpace(match.RankBeforeA) ? match.RankBeforeA : match.PlayerA.ScoreRank;
        var rankB = played && !string.IsNullOrWhiteSpace(match.RankBeforeB) ? match.RankBeforeB : match.PlayerB.ScoreRank;
        string? relation = null;
        var gap = 0;
        if (match.Status == MatchStatus.Completed && !match.IsDraw && match.WinnerPlayerId is Guid winnerId)
        {
            var winnerRank = winnerId == match.PlayerAId ? rankA : rankB;
            var loserRank = winnerId == match.PlayerAId ? rankB : rankA;
            relation = RatingPolicy.RelationOf(winnerRank, loserRank, bands);
            gap = Math.Abs(RatingPolicy.RankIndex(winnerRank, bands) - RatingPolicy.RankIndex(loserRank, bands));
        }

        return new MatchDto(
            match.Id,
            match.TournamentId,
            match.RoundNumber,
            match.TableName,
            match.Status,
            match.PlayerAId,
            match.PlayerA.FullName,
            rankA,
            played && match.RatingBeforeA != 0 ? match.RatingBeforeA : match.PlayerA.Rating,
            match.PlayerBId,
            match.PlayerB.FullName,
            rankB,
            played && match.RatingBeforeB != 0 ? match.RatingBeforeB : match.PlayerB.Rating,
            match.ScoreA,
            match.ScoreB,
            match.WinnerPlayerId,
            match.IsDraw,
            match.RatingDeltaA,
            match.RatingDeltaB,
            RatingPolicy.SuggestedFrameHandicap(rankA, rankB, bands),
            relation,
            gap,
            match.PlayedAt,
            match.Version);
    }
}
