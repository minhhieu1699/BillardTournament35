using Billiards.Domain;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class PublicSiteService
{
    private readonly IAppDbContext _db;

    public PublicSiteService(IAppDbContext db) => _db = db;

    public async Task<PublicOverviewDto> OverviewAsync(CancellationToken ct)
    {
        var tournaments = await PublicTournaments(ct);
        var year = tournaments.Select(t => t.StartDate.Year).DefaultIfEmpty(DateTime.UtcNow.Year).Max();
        var players = await _db.Players.CountAsync(ct);
        var clubs = await _db.Clubs.CountAsync(ct);
        var publicIds = tournaments.Select(t => t.Id).ToList();
        var matches = await _db.Matches.Where(m => publicIds.Contains(m.TournamentId)).ToListAsync(ct);
        var ratings = await RatingsAsync(ct);
        var featured = ratings.OrderByDescending(p => p.MatchesPlayed).ThenByDescending(p => p.Rating).Take(3).ToList();
        var moves = await _db.RatingChanges
            .Where(c => publicIds.Contains(c.TournamentId) && c.RankBefore != c.RankAfter)
            .OrderByDescending(c => c.CreatedAt)
            .Take(8)
            .Select(c => new RankMoveDto(c.PlayerId, c.Player.FullName, c.RankBefore, c.RankAfter, c.Delta, c.CreatedAt, c.Match.Tournament.Name))
            .ToListAsync(ct);
        var news = tournaments
            .Where(t => !string.IsNullOrWhiteSpace(t.LawText))
            .OrderByDescending(t => t.StartDate)
            .Select(t => new PublicNewsDto(t.Id, t.Name, t.LawText, t.StartDate, t.Venue))
            .ToList();
        return new PublicOverviewDto(
            year,
            tournaments.Select(t => t.StartDate.Year).Distinct().Count(),
            clubs,
            players,
            tournaments.Count,
            matches.Count,
            matches.Count(m => m.Status != MatchStatus.Scheduled),
            matches.Count(m => m.Status == MatchStatus.Scheduled),
            featured,
            moves,
            tournaments,
            news);
    }

    public async Task<IReadOnlyList<PublicScheduleItemDto>> ScheduleAsync(CancellationToken ct)
    {
        return await _db.Matches
            .Where(m => m.Tournament.IsPublic)
            .OrderBy(m => m.RoundNumber)
            .ThenBy(m => m.PlayedAt)
            .Select(m => new PublicScheduleItemDto(
                m.Id,
                m.TournamentId,
                m.Tournament.Name,
                m.RoundNumber,
                m.TableName,
                m.Status,
                m.PlayerA.FullName,
                m.RankBeforeA ?? m.PlayerA.ScoreRank,
                m.PlayerB.FullName,
                m.RankBeforeB ?? m.PlayerB.ScoreRank,
                m.ScoreA,
                m.ScoreB,
                m.RatingDeltaA,
                m.RatingDeltaB,
                m.PlayedAt))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PublicClubCardDto>> ClubsAsync(CancellationToken ct)
    {
        var clubs = await _db.Clubs.Include(c => c.Players).OrderBy(c => c.Name).ToListAsync(ct);
        return clubs.Select(c => new PublicClubCardDto(
            c.Id,
            c.Name,
            c.City,
            c.Players.Count,
            c.Players.Count == 0 ? 0 : Math.Round(c.Players.Average(p => p.Rating), 1))).ToList();
    }

    public async Task<PublicClubDetailDto> ClubAsync(Guid id, CancellationToken ct)
    {
        var club = await _db.Clubs.Include(c => c.Players).FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy câu lạc bộ.");
        var players = club.Players
            .OrderByDescending(p => p.Rating)
            .Select(p => new PublicClubPlayerDto(p.Id, p.Code, p.FullName, p.ScoreRank, p.Rating))
            .ToList();
        var average = players.Count == 0 ? 0 : Math.Round(players.Average(p => p.Rating), 1);
        return new PublicClubDetailDto(club.Id, club.Name, club.City, players.Count, average, players);
    }

    public async Task<PublicPlayerDetailDto> PlayerAsync(Guid id, CancellationToken ct)
    {
        var player = await _db.Players.Include(p => p.Club).FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy cơ thủ.");
        var matches = await _db.Matches
            .Where(m => m.Tournament.IsPublic && (m.PlayerAId == id || m.PlayerBId == id) && m.Status != MatchStatus.Scheduled)
            .ToListAsync(ct);
        var wins = matches.Count(m => m.WinnerPlayerId == id);
        var draws = matches.Count(m => m.IsDraw);
        var history = await _db.RatingChanges
            .Where(c => c.PlayerId == id && c.Match.Tournament.IsPublic)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new RatingHistoryDto(
                c.MatchId,
                c.TournamentId,
                c.Match.Tournament.Name,
                c.Match.PlayedAt ?? c.CreatedAt,
                c.Match.PlayerAId == id ? c.Match.PlayerB.FullName : c.Match.PlayerA.FullName,
                c.Match.PlayerAId == id ? c.Match.ScoreA : c.Match.ScoreB,
                c.Match.PlayerAId == id ? c.Match.ScoreB : c.Match.ScoreA,
                c.RatingBefore,
                c.Delta,
                c.RatingAfter,
                c.RankBefore,
                c.RankAfter))
            .ToListAsync(ct);
        return new PublicPlayerDetailDto(
            player.Id,
            player.Code,
            player.FullName,
            player.ClubId,
            player.Club?.Name,
            player.RankLevel,
            player.ScoreRank,
            player.Rating,
            matches.Count,
            wins,
            matches.Count - wins - draws,
            history);
    }

    public async Task<IReadOnlyList<PublicPlayerRatingDto>> RatingsAsync(CancellationToken ct)
    {
        var played = await _db.Matches
            .Where(m => m.Tournament.IsPublic && m.Status != MatchStatus.Scheduled)
            .Select(m => new { m.PlayerAId, m.PlayerBId, m.WinnerPlayerId })
            .ToListAsync(ct);
        var counts = new Dictionary<Guid, int>();
        var wins = new Dictionary<Guid, int>();
        foreach (var match in played)
        {
            counts[match.PlayerAId] = counts.GetValueOrDefault(match.PlayerAId) + 1;
            counts[match.PlayerBId] = counts.GetValueOrDefault(match.PlayerBId) + 1;
            if (match.WinnerPlayerId is Guid winner)
                wins[winner] = wins.GetValueOrDefault(winner) + 1;
        }
        var players = await _db.Players
            .OrderByDescending(p => p.Rating)
            .ThenBy(p => p.FullName)
            .Select(p => new { p.Id, p.Code, p.FullName, ClubName = p.Club != null ? p.Club.Name : null, p.ScoreRank, p.Rating })
            .ToListAsync(ct);
        return players.Select(p => new PublicPlayerRatingDto(
            p.Id, p.Code, p.FullName, p.ClubName, p.ScoreRank, p.Rating, counts.GetValueOrDefault(p.Id), wins.GetValueOrDefault(p.Id))).ToList();
    }

    private async Task<List<PublicTournamentDto>> PublicTournaments(CancellationToken ct)
    {
        var rows = await _db.Tournaments.Where(t => t.IsPublic).OrderByDescending(t => t.StartDate).ToListAsync(ct);
        var regs = await _db.Registrations.Where(r => r.Tournament.IsPublic).ToListAsync(ct);
        return rows.Select(t =>
        {
            var mine = regs.Where(r => r.TournamentId == t.Id).ToList();
            return new PublicTournamentDto(
                t.Id, t.Code, t.Name, t.BannerUrl, t.Organizer, t.Venue, t.StartDate, t.EndDate, t.RegistrationDeadline,
                t.Discipline, t.Format, t.Status, t.MaxPlayers,
                mine.Count(r => r.Status == RegistrationStatus.Confirmed || r.Status == RegistrationStatus.Paid),
                mine.Count(r => r.Status == RegistrationStatus.Waitlisted),
                t.EntryFee, t.RequirePayment, t.LawText);
        }).ToList();
    }
}
