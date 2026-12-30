using Billiards.Domain;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class PlayerService
{
    private readonly IAppDbContext _db;
    private readonly AuditRecorder _audit;
    private readonly IValidator<UpsertPlayerRequest> _validator;
    private readonly RankConfigService _ranks;

    public PlayerService(IAppDbContext db, AuditRecorder audit, IValidator<UpsertPlayerRequest> validator, RankConfigService ranks)
    {
        _db = db;
        _audit = audit;
        _validator = validator;
        _ranks = ranks;
    }

    public async Task<Page<PlayerDto>> ListAsync(PlayerQuery query, CancellationToken ct)
    {
        var (page, size) = ServiceSupport.NormalizePage(query.Page, query.PageSize);
        var players = _db.Players.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.RankLevel))
            players = players.Where(p => p.RankLevel == query.RankLevel);
        if (query.ClubId is Guid clubId)
            players = players.Where(p => p.ClubId == clubId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            players = players.Where(p =>
                p.FullName.ToLower().Contains(term)
                || p.Phone.Contains(term)
                || p.Code.ToLower().Contains(term)
                || (p.Club != null && p.Club.Name.ToLower().Contains(term)));
        }

        var total = await players.CountAsync(ct);
        var items = await players
            .OrderBy(p => p.FullName)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(p => new PlayerDto(
                p.Id,
                p.Code,
                p.FullName,
                p.AvatarUrl,
                p.DateOfBirth,
                p.Phone,
                p.Address,
                p.ClubId,
                p.Club != null ? p.Club.Name : null,
                p.RankLevel,
                p.Rating,
                p.ScoreRank,
                p.Registrations.Count(r =>
                    r.Status == RegistrationStatus.Pending
                    || r.Status == RegistrationStatus.Confirmed
                    || r.Status == RegistrationStatus.Paid
                    || r.Status == RegistrationStatus.Waitlisted),
                p.Titles.Select(t => new PlayerTitleInput(t.Title, t.Year)).ToList(),
                p.Version))
            .ToListAsync(ct);
        return new Page<PlayerDto>(items, total, page, size);
    }

    public async Task<PlayerDto> GetAsync(Guid id, CancellationToken ct)
    {
        var player = await LoadAsync(id, ct);
        return Map(player);
    }

    public async Task<IReadOnlyList<PlayerParticipationDto>> HistoryAsync(Guid id, CancellationToken ct)
    {
        if (!await _db.Players.AnyAsync(p => p.Id == id, ct))
            throw new AppException(404, "Không tìm thấy cơ thủ.");

        return await _db.Registrations
            .Where(r => r.PlayerId == id)
            .OrderByDescending(r => r.Tournament.StartDate)
            .Select(r => new PlayerParticipationDto(
                r.TournamentId,
                r.Tournament.Name,
                r.Tournament.Code,
                r.Status,
                r.Tournament.StartDate))
            .ToListAsync(ct);
    }

    public async Task<PlayerDto> CreateAsync(UpsertPlayerRequest request, CancellationToken ct)
    {
        await _validator.EnsureAsync(request, ct);
        await _ranks.EnsureLevelAsync(request.RankLevel, ct);
        var player = await CreateEntityAsync(request.FullName, request.Phone, request.ClubId, null, request.DateOfBirth, request.Address, request.AvatarUrl, request.RankLevel, request.Titles, ct);
        _audit.Add("player.create", "Player", player.Id, null, $"Thêm cơ thủ {player.FullName}.");
        await _db.SaveChangesAsync(ct);
        return Map(await LoadAsync(player.Id, ct));
    }

    public async Task<Player> FindOrCreateByPhoneAsync(string fullName, string phone, string? clubName, DateOnly? dateOfBirth, string? address, CancellationToken ct)
    {
        var normalized = PhoneNormalizer.Normalize(phone);
        var existing = await _db.Players.FirstOrDefaultAsync(p => p.Phone == normalized, ct);
        if (existing is not null)
            return existing;

        Guid? clubId = null;
        if (!string.IsNullOrWhiteSpace(clubName))
        {
            var trimmed = clubName.Trim();
            var club = await _db.Clubs.FirstOrDefaultAsync(c => c.Name.ToLower() == trimmed.ToLower(), ct);
            if (club is null)
            {
                club = new Club
                {
                    Id = Guid.NewGuid(),
                    Name = trimmed,
                    CreatedAt = DateTime.UtcNow
                };
                _db.Clubs.Add(club);
            }
            clubId = club.Id;
        }

        return await CreateEntityAsync(fullName, normalized, clubId, null, dateOfBirth, address, null, await _ranks.DefaultLevelCodeAsync(ct), null, ct);
    }

    public async Task<PlayerDto> UpdateAsync(Guid id, UpsertPlayerRequest request, CancellationToken ct)
    {
        await _validator.EnsureAsync(request, ct);
        await _ranks.EnsureLevelAsync(request.RankLevel, ct);
        var player = await LoadAsync(id, ct);
        ServiceSupport.EnsureVersion(player.Version, request.Version);
        var phone = PhoneNormalizer.Normalize(request.Phone);
        if (await _db.Players.AnyAsync(p => p.Id != id && p.Phone == phone, ct))
            throw new AppException(409, "Số điện thoại đã thuộc cơ thủ khác.");
        await EnsureClubAsync(request.ClubId, ct);

        player.FullName = request.FullName.Trim();
        player.Phone = phone;
        player.AvatarUrl = string.IsNullOrWhiteSpace(request.AvatarUrl) ? null : request.AvatarUrl.Trim();
        player.DateOfBirth = request.DateOfBirth;
        player.Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim();
        player.ClubId = request.ClubId;
        var rankChanged = player.RankLevel != request.RankLevel;
        player.RankLevel = request.RankLevel;
        if (rankChanged && !await _db.RatingChanges.AnyAsync(c => c.PlayerId == id, ct))
        {
            player.RatingSeed = await _ranks.SeedAsync(request.RankLevel, ct);
            player.Rating = player.RatingSeed;
            player.ScoreRank = await _ranks.RankOfAsync(player.Rating, ct);
        }
        player.Version++;
        _db.PlayerTitles.RemoveRange(player.Titles);
        AddTitles(player, request.Titles);
        _audit.Add("player.update", "Player", player.Id, null, $"Cập nhật cơ thủ {player.FullName}.");
        await _db.SaveChangesAsync(ct);
        return Map(await LoadAsync(id, ct));
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var player = await _db.Players.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy cơ thủ.");
        if (await _db.Registrations.AnyAsync(r => r.PlayerId == id, ct))
            throw new AppException(409, "Cơ thủ đã có đăng ký giải, không thể xóa.");
        if (await _db.Matches.AnyAsync(m => m.PlayerAId == id || m.PlayerBId == id, ct))
            throw new AppException(409, "Cơ thủ đã có trận đấu, không thể xóa.");
        _db.Players.Remove(player);
        _audit.Add("player.delete", "Player", player.Id, null, $"Xóa cơ thủ {player.FullName}.");
        await _db.SaveChangesAsync(ct);
    }

    private async Task<Player> CreateEntityAsync(
        string fullName,
        string phone,
        Guid? clubId,
        string? unused,
        DateOnly? dateOfBirth,
        string? address,
        string? avatarUrl,
        string rankLevel,
        PlayerTitleInput[]? titles,
        CancellationToken ct)
    {
        _ = unused;
        var normalized = PhoneNormalizer.Normalize(phone);
        if (await _db.Players.AnyAsync(p => p.Phone == normalized, ct))
            throw new AppException(409, "Số điện thoại đã thuộc cơ thủ khác.");
        await EnsureClubAsync(clubId, ct);
        await _ranks.EnsureLevelAsync(rankLevel, ct);
        var seed = await _ranks.SeedAsync(rankLevel, ct);
        var sequence = (await _db.Players.MaxAsync(p => (int?)p.Sequence, ct) ?? 0) + 1;
        var player = new Player
        {
            Id = Guid.NewGuid(),
            Sequence = sequence,
            Code = $"P{sequence:0000}",
            FullName = fullName.Trim(),
            Phone = normalized,
            ClubId = clubId,
            DateOfBirth = dateOfBirth,
            Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
            AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim(),
            RankLevel = rankLevel,
            RatingSeed = seed,
            Rating = seed,
            ScoreRank = await _ranks.RankOfAsync(seed, ct),
            CreatedAt = DateTime.UtcNow
        };
        AddTitles(player, titles);
        _db.Players.Add(player);
        return player;
    }

    private async Task EnsureClubAsync(Guid? clubId, CancellationToken ct)
    {
        if (clubId is not Guid id)
            return;
        if (_db.Clubs.Local.Any(c => c.Id == id))
            return;
        if (!await _db.Clubs.AnyAsync(c => c.Id == id, ct))
            throw new AppException(400, "Câu lạc bộ không tồn tại.");
    }

    private static void AddTitles(Player player, PlayerTitleInput[]? titles)
    {
        foreach (var title in titles ?? [])
        {
            if (string.IsNullOrWhiteSpace(title.Title))
                continue;
            player.Titles.Add(new PlayerTitle
            {
                Id = Guid.NewGuid(),
                PlayerId = player.Id,
                Title = title.Title.Trim(),
                Year = title.Year
            });
        }
    }

    private async Task<Player> LoadAsync(Guid id, CancellationToken ct) =>
        await _db.Players.Include(p => p.Club).Include(p => p.Titles).Include(p => p.Registrations)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
        ?? throw new AppException(404, "Không tìm thấy cơ thủ.");

    private static PlayerDto Map(Player player) => new(
        player.Id,
        player.Code,
        player.FullName,
        player.AvatarUrl,
        player.DateOfBirth,
        player.Phone,
        player.Address,
        player.ClubId,
        player.Club?.Name,
        player.RankLevel,
        player.Rating,
        player.ScoreRank,
        player.Registrations.Count(r => RegistrationPolicy.IsActive(r.Status)),
        player.Titles.OrderByDescending(t => t.Year).Select(t => new PlayerTitleInput(t.Title, t.Year)).ToArray(),
        player.Version);
}
