using Billiards.Domain;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class TournamentService
{
    private readonly IAppDbContext _db;
    private readonly AuditRecorder _audit;
    private readonly IValidator<UpsertTournamentRequest> _upsertValidator;
    private readonly IValidator<DuplicateTournamentRequest> _duplicateValidator;

    public TournamentService(
        IAppDbContext db,
        AuditRecorder audit,
        IValidator<UpsertTournamentRequest> upsertValidator,
        IValidator<DuplicateTournamentRequest> duplicateValidator)
    {
        _db = db;
        _audit = audit;
        _upsertValidator = upsertValidator;
        _duplicateValidator = duplicateValidator;
    }

    public async Task<Page<TournamentListItemDto>> ListAsync(TournamentQuery query, CancellationToken ct)
    {
        var (page, size) = ServiceSupport.NormalizePage(query.Page, query.PageSize);
        var source = Filtered(query);
        var total = await source.CountAsync(ct);
        var rows = await source
            .OrderByDescending(t => t.StartDate)
            .ThenBy(t => t.Name)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(t => new
            {
                t.Id,
                t.Code,
                t.Name,
                t.Organizer,
                t.Venue,
                t.StartDate,
                t.EndDate,
                t.Discipline,
                t.Format,
                t.Status,
                t.MaxPlayers,
                t.IsPublic,
                t.Version,
                Occupied = t.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed || r.Status == RegistrationStatus.Paid),
                Pending = t.Registrations.Count(r => r.Status == RegistrationStatus.Pending),
                Waitlisted = t.Registrations.Count(r => r.Status == RegistrationStatus.Waitlisted)
            })
            .ToListAsync(ct);

        var items = rows.Select(t => new TournamentListItemDto(
            t.Id, t.Code, t.Name, t.Organizer, t.Venue, t.StartDate, t.EndDate, t.Discipline, t.Format,
            t.Status, t.MaxPlayers, t.Occupied, t.Pending, t.Waitlisted, t.IsPublic, t.Version)).ToArray();
        return new Page<TournamentListItemDto>(items, total, page, size);
    }

    public async Task<TournamentDto> GetAsync(Guid id, CancellationToken ct) =>
        Map(await LoadAsync(id, ct), await CountsAsync(id, ct));

    public async Task<TournamentDto> CreateAsync(UpsertTournamentRequest request, CancellationToken ct)
    {
        await _upsertValidator.EnsureAsync(request, ct);
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Tournaments.AnyAsync(t => t.Code == code, ct))
            throw new AppException(409, "Mã giải đã tồn tại.");

        var now = DateTime.UtcNow;
        var id = Guid.NewGuid();
        var tournament = new Tournament
        {
            Id = id,
            Code = code,
            CreatedAt = now,
            UpdatedAt = now,
            Status = TournamentStatus.Draft,
            Rules = new TournamentRules { TournamentId = id }
        };
        Apply(tournament, request, lockStructure: false);
        _db.Tournaments.Add(tournament);
        _audit.Add("tournament.create", "Tournament", id, id, $"Tạo giải {tournament.Name}.");
        await _db.SaveChangesAsync(ct);
        return Map(tournament, (0, 0, 0, 0));
    }

    public async Task<TournamentDto> UpdateAsync(Guid id, UpsertTournamentRequest request, CancellationToken ct)
    {
        await _upsertValidator.EnsureAsync(request, ct);
        var tournament = await LoadAsync(id, ct);
        if (!TournamentStatusPolicy.CanEditDescription(tournament.Status))
            throw new AppException(400, "Giải đã hủy, không thể chỉnh sửa.");
        ServiceSupport.EnsureVersion(tournament.Version, request.Version);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Tournaments.AnyAsync(t => t.Id != id && t.Code == code, ct))
            throw new AppException(409, "Mã giải đã tồn tại.");

        var occupied = await OccupiedAsync(id, ct);
        if (request.MaxPlayers < occupied)
            throw new AppException(400, "Số cơ thủ tối đa nhỏ hơn số suất đã xác nhận.");

        var lockStructure = !TournamentStatusPolicy.CanEditStructure(tournament.Status);
        if (lockStructure && StructureChanged(tournament, request))
            throw new AppException(400, "Thể thức, bộ môn và luật đã khóa. Hãy mở lại đăng ký trước khi sửa.");

        Apply(tournament, request, lockStructure);
        tournament.Version++;
        tournament.UpdatedAt = DateTime.UtcNow;
        _audit.Add("tournament.update", "Tournament", id, id, $"Cập nhật giải {tournament.Name}.");
        await _db.SaveChangesAsync(ct);
        return Map(tournament, await CountsAsync(id, ct));
    }

    public async Task<TournamentDto> ChangeStatusAsync(Guid id, ChangeStatusRequest request, CancellationToken ct)
    {
        var tournament = await LoadAsync(id, ct);
        ServiceSupport.EnsureVersion(tournament.Version, request.Version);
        if (request.Status == TournamentStatus.Cancelled)
        {
            if (tournament.Status == TournamentStatus.Cancelled)
                throw new AppException(400, "Giải đã ở trạng thái hủy.");
            tournament.StatusBeforeCancel = tournament.Status;
            tournament.Status = TournamentStatus.Cancelled;
        }
        else
        {
            if (!TournamentStatusPolicy.CanTransition(tournament.Status, request.Status))
                throw new AppException(400, "Không thể chuyển trạng thái giải theo chiều này.");
            if (request.Status == TournamentStatus.InProgress)
            {
                var occupied = await OccupiedAsync(id, ct);
                if (occupied < 2)
                    throw new AppException(400, "Cần ít nhất 2 cơ thủ đã xác nhận trước khi bắt đầu giải.");
            }
            tournament.Status = request.Status;
        }

        tournament.Version++;
        tournament.UpdatedAt = DateTime.UtcNow;
        _audit.Add("tournament.status", "Tournament", id, id, $"Chuyển giải {tournament.Code} sang {tournament.Status}.");
        await _db.SaveChangesAsync(ct);
        return Map(tournament, await CountsAsync(id, ct));
    }

    public async Task<TournamentDto> RestoreAsync(Guid id, long version, CancellationToken ct)
    {
        var tournament = await LoadAsync(id, ct);
        ServiceSupport.EnsureVersion(tournament.Version, version);
        if (tournament.Status != TournamentStatus.Cancelled || tournament.StatusBeforeCancel is null)
            throw new AppException(400, "Chỉ khôi phục được giải đang hủy.");
        tournament.Status = tournament.StatusBeforeCancel.Value;
        tournament.StatusBeforeCancel = null;
        tournament.Version++;
        tournament.UpdatedAt = DateTime.UtcNow;
        _audit.Add("tournament.restore", "Tournament", id, id, $"Khôi phục giải {tournament.Code} về {tournament.Status}.");
        await _db.SaveChangesAsync(ct);
        return Map(tournament, await CountsAsync(id, ct));
    }

    public async Task<TournamentDto> DuplicateAsync(Guid id, DuplicateTournamentRequest request, CancellationToken ct)
    {
        await _duplicateValidator.EnsureAsync(request, ct);
        var source = await LoadAsync(id, ct);
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.Tournaments.AnyAsync(t => t.Code == code, ct))
            throw new AppException(409, "Mã giải đã tồn tại.");

        var now = DateTime.UtcNow;
        var copyId = Guid.NewGuid();
        var copy = new Tournament
        {
            Id = copyId,
            Code = code,
            Name = request.Name.Trim(),
            BannerUrl = source.BannerUrl,
            Organizer = source.Organizer,
            Venue = source.Venue,
            StartDate = source.StartDate,
            EndDate = source.EndDate,
            RegistrationDeadline = source.RegistrationDeadline,
            MaxPlayers = source.MaxPlayers,
            Discipline = source.Discipline,
            Format = source.Format,
            LawText = source.LawText,
            EntryFee = source.EntryFee,
            RequirePayment = source.RequirePayment,
            IsPublic = source.IsPublic,
            Status = TournamentStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now,
            Rules = new TournamentRules { TournamentId = copyId }
        };
        CopyRules(source.Rules!, copy.Rules!);
        _db.Tournaments.Add(copy);
        _audit.Add("tournament.duplicate", "Tournament", copyId, copyId, $"Nhân bản từ {source.Code} thành {copy.Code}.");
        await _db.SaveChangesAsync(ct);
        return Map(copy, (0, 0, 0, 0));
    }

    public async Task<IReadOnlyList<AuditDto>> ActivityAsync(Guid id, CancellationToken ct)
    {
        if (!await _db.Tournaments.AnyAsync(t => t.Id == id, ct))
            throw new AppException(404, "Không tìm thấy giải đấu.");

        var logs = await _db.AuditLogs
            .Where(a => a.TournamentId == id)
            .OrderByDescending(a => a.CreatedAt)
            .Take(100)
            .Select(a => new AuditDto(
                a.Id,
                a.Action,
                a.Summary,
                a.CreatedAt,
                _db.Users.Where(u => u.Id == a.ActorUserId).Select(u => u.FullName).FirstOrDefault()))
            .ToListAsync(ct);
        return logs;
    }

    public async Task<IReadOnlyList<PublicTournamentDto>> PublicListAsync(CancellationToken ct)
    {
        return await _db.Tournaments
            .Where(t => t.IsPublic && t.Status != TournamentStatus.Draft && t.Status != TournamentStatus.Cancelled)
            .OrderByDescending(t => t.StartDate)
            .Select(t => new PublicTournamentDto(
                t.Id,
                t.Code,
                t.Name,
                t.BannerUrl,
                t.Organizer,
                t.Venue,
                t.StartDate,
                t.EndDate,
                t.RegistrationDeadline,
                t.Discipline,
                t.Format,
                t.Status,
                t.MaxPlayers,
                t.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed || r.Status == RegistrationStatus.Paid),
                t.Registrations.Count(r => r.Status == RegistrationStatus.Waitlisted),
                t.EntryFee,
                t.RequirePayment,
                t.LawText))
            .ToListAsync(ct);
    }

    public async Task<PublicTournamentDto> PublicGetAsync(Guid id, CancellationToken ct)
    {
        var list = await PublicListAsync(ct);
        return list.FirstOrDefault(t => t.Id == id) ?? throw new AppException(404, "Không tìm thấy giải công khai.");
    }

    private IQueryable<Tournament> Filtered(TournamentQuery query)
    {
        var source = _db.Tournaments.AsQueryable();
        if (query.Status is TournamentStatus status)
            source = source.Where(t => t.Status == status);
        if (query.Discipline is Discipline discipline)
            source = source.Where(t => t.Discipline == discipline);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            source = source.Where(t =>
                t.Name.ToLower().Contains(term)
                || t.Code.ToLower().Contains(term)
                || t.Organizer.ToLower().Contains(term)
                || t.Venue.ToLower().Contains(term));
        }
        return source;
    }

    private async Task<Tournament> LoadAsync(Guid id, CancellationToken ct) =>
        await _db.Tournaments.Include(t => t.Rules).FirstOrDefaultAsync(t => t.Id == id, ct)
        ?? throw new AppException(404, "Không tìm thấy giải đấu.");

    private async Task<int> OccupiedAsync(Guid id, CancellationToken ct) =>
        await _db.Registrations.CountAsync(r =>
            r.TournamentId == id && (r.Status == RegistrationStatus.Confirmed || r.Status == RegistrationStatus.Paid), ct);

    private async Task<(int Occupied, int Pending, int Waitlisted, int Rejected)> CountsAsync(Guid id, CancellationToken ct)
    {
        var rows = await _db.Registrations.Where(r => r.TournamentId == id).Select(r => r.Status).ToListAsync(ct);
        return (
            rows.Count(RegistrationPolicy.OccupiesSlot),
            rows.Count(s => s == RegistrationStatus.Pending),
            rows.Count(s => s == RegistrationStatus.Waitlisted),
            rows.Count(s => s == RegistrationStatus.Rejected));
    }

    private static void Apply(Tournament tournament, UpsertTournamentRequest request, bool lockStructure)
    {
        tournament.Code = request.Code.Trim().ToUpperInvariant();
        tournament.Name = request.Name.Trim();
        tournament.BannerUrl = string.IsNullOrWhiteSpace(request.BannerUrl) ? null : request.BannerUrl.Trim();
        tournament.Organizer = request.Organizer.Trim();
        tournament.Venue = request.Venue.Trim();
        tournament.StartDate = request.StartDate;
        tournament.EndDate = request.EndDate;
        tournament.RegistrationDeadline = request.RegistrationDeadline;
        tournament.LawText = string.IsNullOrWhiteSpace(request.LawText) ? null : request.LawText.Trim();
        tournament.EntryFee = request.EntryFee;
        tournament.RequirePayment = request.RequirePayment;
        tournament.IsPublic = request.IsPublic;
        if (!lockStructure)
        {
            tournament.MaxPlayers = request.MaxPlayers;
            tournament.Discipline = request.Discipline;
            tournament.Format = request.Format;
            TournamentMapper.ApplyRules(tournament.Rules!, request.Rules);
        }
    }

    private static bool StructureChanged(Tournament tournament, UpsertTournamentRequest request)
    {
        var rules = tournament.Rules!;
        return tournament.MaxPlayers != request.MaxPlayers
            || tournament.Discipline != request.Discipline
            || tournament.Format != request.Format
            || rules.WinCondition != request.Rules.WinCondition
            || rules.TargetValue != request.Rules.TargetValue
            || rules.AllowDraw != request.Rules.AllowDraw
            || rules.QualifiersPerGroup != request.Rules.QualifiersPerGroup
            || rules.WinPoints != request.Rules.WinPoints
            || rules.DrawPoints != request.Rules.DrawPoints
            || rules.LossPoints != request.Rules.LossPoints
            || rules.ForfeitOutcome != request.Rules.ForfeitOutcome
            || rules.NoShowOutcome != request.Rules.NoShowOutcome
            || rules.RankingCriteria != ServiceSupport.SerializeCriteria(request.Rules.RankingCriteria);
    }

    private static void CopyRules(TournamentRules source, TournamentRules target)
    {
        target.WinCondition = source.WinCondition;
        target.TargetValue = source.TargetValue;
        target.AllowDraw = source.AllowDraw;
        target.QualifiersPerGroup = source.QualifiersPerGroup;
        target.WinPoints = source.WinPoints;
        target.DrawPoints = source.DrawPoints;
        target.LossPoints = source.LossPoints;
        target.ForfeitOutcome = source.ForfeitOutcome;
        target.NoShowOutcome = source.NoShowOutcome;
        target.RankingCriteria = source.RankingCriteria;
    }

    private static TournamentDto Map(Tournament tournament, (int Occupied, int Pending, int Waitlisted, int Rejected) counts) => new(
        tournament.Id,
        tournament.Code,
        tournament.Name,
        tournament.BannerUrl,
        tournament.Organizer,
        tournament.Venue,
        tournament.StartDate,
        tournament.EndDate,
        tournament.RegistrationDeadline,
        tournament.MaxPlayers,
        tournament.Discipline,
        tournament.Format,
        tournament.LawText,
        tournament.EntryFee,
        tournament.RequirePayment,
        tournament.IsPublic,
        tournament.Status,
        counts.Occupied,
        counts.Pending,
        counts.Waitlisted,
        counts.Rejected,
        TournamentMapper.ToRules(tournament.Rules!),
        tournament.Version,
        tournament.UpdatedAt);
}
