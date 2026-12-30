using Billiards.Domain;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class RegistrationService
{
    private readonly IAppDbContext _db;
    private readonly PlayerService _players;
    private readonly AuditRecorder _audit;
    private readonly IValidator<CreateRegistrationRequest> _createValidator;
    private readonly IValidator<PublicRegisterRequest> _publicValidator;
    private readonly IValidator<BulkIdsRequest> _bulkValidator;

    public RegistrationService(
        IAppDbContext db,
        PlayerService players,
        AuditRecorder audit,
        IValidator<CreateRegistrationRequest> createValidator,
        IValidator<PublicRegisterRequest> publicValidator,
        IValidator<BulkIdsRequest> bulkValidator)
    {
        _db = db;
        _players = players;
        _audit = audit;
        _createValidator = createValidator;
        _publicValidator = publicValidator;
        _bulkValidator = bulkValidator;
    }

    public async Task<IReadOnlyList<RegistrationDto>> ListAsync(Guid tournamentId, RegistrationQuery query, CancellationToken ct)
    {
        await EnsureTournamentAsync(tournamentId, ct);
        var source = _db.Registrations.Where(r => r.TournamentId == tournamentId);
        if (query.Status is RegistrationStatus status)
            source = source.Where(r => r.Status == status);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            source = source.Where(r =>
                r.Player.FullName.ToLower().Contains(term)
                || r.Player.Phone.Contains(term)
                || r.Player.Code.ToLower().Contains(term)
                || (r.Player.Club != null && r.Player.Club.Name.ToLower().Contains(term)));
        }

        return await source
            .OrderBy(r => r.Status == RegistrationStatus.Waitlisted ? 1 : 0)
            .ThenBy(r => r.WaitlistOrder)
            .ThenBy(r => r.Player.FullName)
            .Select(r => new RegistrationDto(
                r.Id,
                r.TournamentId,
                r.PlayerId,
                r.Player.Code,
                r.Player.FullName,
                r.Player.Phone,
                r.Player.Club != null ? r.Player.Club.Name : null,
                r.Player.RankLevel,
                r.Status,
                r.WaitlistOrder,
                r.CreatedAt,
                r.ConfirmedAt,
                r.Version))
            .ToListAsync(ct);
    }

    public async Task<RegistrationDto> AddAsync(Guid tournamentId, CreateRegistrationRequest request, CancellationToken ct)
    {
        await _createValidator.EnsureAsync(request, ct);
        var tournament = await LoadTournamentAsync(tournamentId, ct);
        if (!RegistrationPolicy.CanManageRoster(tournament.Status))
            throw new AppException(400, "Chỉ thêm cơ thủ khi giải đang mở hoặc đã đóng đăng ký.");
        if (!await _db.Players.AnyAsync(p => p.Id == request.PlayerId, ct))
            throw new AppException(404, "Không tìm thấy cơ thủ.");

        var registration = await AdmitAsync(tournament, request.PlayerId, request.AutoConfirm, ct);
        await _db.SaveChangesAsync(ct);
        return await MapAsync(registration.Id, ct);
    }

    public async Task<RegistrationDto> PublicRegisterAsync(Guid tournamentId, PublicRegisterRequest request, CancellationToken ct)
    {
        await _publicValidator.EnsureAsync(request, ct);
        var tournament = await LoadTournamentAsync(tournamentId, ct);
        if (!tournament.IsPublic || tournament.Status != TournamentStatus.RegistrationOpen)
            throw new AppException(400, "Giải chưa mở đăng ký công khai.");

        var player = await _players.FindOrCreateByPhoneAsync(request.FullName, request.Phone, request.ClubName, request.DateOfBirth, request.Address, ct);
        var registration = await AdmitAsync(tournament, player.Id, autoConfirm: false, ct);
        await _db.SaveChangesAsync(ct);
        return await MapAsync(registration.Id, ct);
    }

    public async Task<BulkConfirmResult> ConfirmManyAsync(Guid tournamentId, BulkIdsRequest request, CancellationToken ct)
    {
        await _bulkValidator.EnsureAsync(request, ct);
        var tournament = await LoadTournamentAsync(tournamentId, ct);
        if (!RegistrationPolicy.CanManageRoster(tournament.Status))
            throw new AppException(400, "Không thể xác nhận đăng ký ở trạng thái hiện tại.");

        var occupied = await OccupiedAsync(tournamentId, ct);
        var confirmed = new List<Guid>();
        var skipped = new List<Guid>();
        foreach (var id in request.Ids.Distinct())
        {
            var registration = await _db.Registrations.Include(r => r.Player)
                .FirstOrDefaultAsync(r => r.Id == id && r.TournamentId == tournamentId, ct);
            if (registration is null || !RegistrationPolicy.CanConfirm(registration.Status, occupied, tournament.MaxPlayers))
            {
                skipped.Add(id);
                continue;
            }
            MarkConfirmed(registration, tournament);
            occupied++;
            confirmed.Add(id);
        }

        if (confirmed.Count > 0)
            _audit.Add("registration.confirm", "Tournament", tournamentId, tournamentId, $"Xác nhận {confirmed.Count} đăng ký.");
        await _db.SaveChangesAsync(ct);
        return new BulkConfirmResult(confirmed.Count, skipped.Count, confirmed, skipped);
    }

    public Task<RegistrationDto> ConfirmAsync(Guid tournamentId, Guid registrationId, CancellationToken ct) =>
        ChangeOneAsync(tournamentId, registrationId, "confirm", ct);

    public Task<RegistrationDto> RejectAsync(Guid tournamentId, Guid registrationId, CancellationToken ct) =>
        ChangeOneAsync(tournamentId, registrationId, "reject", ct);

    public Task<RegistrationDto> CancelAsync(Guid tournamentId, Guid registrationId, CancellationToken ct) =>
        ChangeOneAsync(tournamentId, registrationId, "cancel", ct);

    public Task<RegistrationDto> MarkPaidAsync(Guid tournamentId, Guid registrationId, CancellationToken ct) =>
        ChangeOneAsync(tournamentId, registrationId, "pay", ct);

    private async Task<RegistrationDto> ChangeOneAsync(Guid tournamentId, Guid registrationId, string action, CancellationToken ct)
    {
        var tournament = await LoadTournamentAsync(tournamentId, ct);
        if (!RegistrationPolicy.CanManageRoster(tournament.Status))
            throw new AppException(400, "Không thể cập nhật đăng ký ở trạng thái hiện tại.");

        var registration = await _db.Registrations.Include(r => r.Player)
            .FirstOrDefaultAsync(r => r.Id == registrationId && r.TournamentId == tournamentId, ct)
            ?? throw new AppException(404, "Không tìm thấy đăng ký.");

        var occupied = await OccupiedAsync(tournamentId, ct);
        switch (action)
        {
            case "confirm":
                if (!RegistrationPolicy.CanConfirm(registration.Status, occupied, tournament.MaxPlayers))
                    throw new AppException(400, "Suất đã đầy hoặc đăng ký không còn chờ xác nhận.");
                MarkConfirmed(registration, tournament);
                break;
            case "reject":
                if (!RegistrationPolicy.CanReject(registration.Status))
                    throw new AppException(400, "Chỉ từ chối đăng ký đang chờ hoặc trong danh sách chờ.");
                registration.Status = RegistrationStatus.Rejected;
                registration.WaitlistOrder = null;
                Notify(registration, tournament, "Đăng ký bị từ chối", $"Đăng ký tham gia {tournament.Name} đã bị từ chối.");
                break;
            case "cancel":
                if (!RegistrationPolicy.CanCancel(registration.Status))
                    throw new AppException(400, "Đăng ký này không thể hủy.");
                registration.Status = RegistrationStatus.Cancelled;
                registration.WaitlistOrder = null;
                registration.ConfirmedAt = null;
                Notify(registration, tournament, "Đăng ký đã hủy", $"Suất tham gia {tournament.Name} đã được hủy.");
                break;
            case "pay":
                if (!RegistrationPolicy.CanMarkPaid(registration.Status, tournament.RequirePayment))
                    throw new AppException(400, "Chỉ ghi nhận thanh toán cho suất đã xác nhận của giải có lệ phí.");
                registration.Status = RegistrationStatus.Paid;
                Notify(registration, tournament, "Đã ghi nhận lệ phí", $"Lệ phí giải {tournament.Name} đã được ghi nhận.");
                break;
        }

        registration.UpdatedAt = DateTime.UtcNow;
        registration.Version++;
        _audit.Add($"registration.{action}", "Registration", registration.Id, tournamentId, $"{action} đăng ký của {registration.Player.FullName}.");
        await _db.SaveChangesAsync(ct);
        return await MapAsync(registration.Id, ct);
    }

    private async Task<TournamentRegistration> AdmitAsync(Tournament tournament, Guid playerId, bool autoConfirm, CancellationToken ct)
    {
        var existing = await _db.Registrations
            .FirstOrDefaultAsync(r => r.TournamentId == tournament.Id && r.PlayerId == playerId, ct);
        if (existing is not null && RegistrationPolicy.IsActive(existing.Status))
            throw new AppException(409, "Cơ thủ đã có suất trong giải này.");

        var occupied = await OccupiedAsync(tournament.Id, ct);
        var kind = RegistrationPolicy.Admit(occupied, tournament.MaxPlayers);
        var now = DateTime.UtcNow;
        var registration = existing ?? new TournamentRegistration
        {
            Id = Guid.NewGuid(),
            TournamentId = tournament.Id,
            PlayerId = playerId,
            CreatedAt = now
        };
        registration.UpdatedAt = now;
        registration.ConfirmedAt = null;
        registration.Status = kind == AdmissionKind.Waitlisted ? RegistrationStatus.Waitlisted : RegistrationStatus.Pending;
        registration.WaitlistOrder = kind == AdmissionKind.Waitlisted ? await NextWaitlistOrderAsync(tournament.Id, ct) : null;
        registration.Player = _db.Players.Local.FirstOrDefault(p => p.Id == playerId)
            ?? await _db.Players.FirstAsync(p => p.Id == playerId, ct);
        if (existing is null)
            _db.Registrations.Add(registration);

        if (autoConfirm && RegistrationPolicy.CanConfirm(registration.Status, occupied, tournament.MaxPlayers))
            MarkConfirmed(registration, tournament);

        _audit.Add("registration.add", "Registration", registration.Id, tournament.Id, $"Ghi danh {registration.Player.FullName} vào {tournament.Code} ({registration.Status}).");
        return registration;
    }

    private void MarkConfirmed(TournamentRegistration registration, Tournament tournament)
    {
        registration.Status = RegistrationStatus.Confirmed;
        registration.WaitlistOrder = null;
        registration.ConfirmedAt = DateTime.UtcNow;
        registration.UpdatedAt = DateTime.UtcNow;
        registration.Version++;
        Notify(registration, tournament, "Đăng ký đã được xác nhận", $"Bạn đã được xác nhận tham gia {tournament.Name}.");
    }

    private void Notify(TournamentRegistration registration, Tournament tournament, string title, string body)
    {
        _db.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            PlayerId = registration.PlayerId,
            UserId = registration.Player?.UserId,
            Title = title,
            Body = body,
            CreatedAt = DateTime.UtcNow
        });
    }

    private async Task<int> NextWaitlistOrderAsync(Guid tournamentId, CancellationToken ct) =>
        (await _db.Registrations.Where(r => r.TournamentId == tournamentId && r.Status == RegistrationStatus.Waitlisted)
            .MaxAsync(r => (int?)r.WaitlistOrder, ct) ?? 0) + 1;

    private async Task<int> OccupiedAsync(Guid tournamentId, CancellationToken ct) =>
        await _db.Registrations.CountAsync(r =>
            r.TournamentId == tournamentId && (r.Status == RegistrationStatus.Confirmed || r.Status == RegistrationStatus.Paid), ct);

    private async Task EnsureTournamentAsync(Guid id, CancellationToken ct)
    {
        if (!await _db.Tournaments.AnyAsync(t => t.Id == id, ct))
            throw new AppException(404, "Không tìm thấy giải đấu.");
    }

    private async Task<Tournament> LoadTournamentAsync(Guid id, CancellationToken ct) =>
        await _db.Tournaments.FirstOrDefaultAsync(t => t.Id == id, ct)
        ?? throw new AppException(404, "Không tìm thấy giải đấu.");

    private async Task<RegistrationDto> MapAsync(Guid id, CancellationToken ct) =>
        await _db.Registrations.Where(r => r.Id == id).Select(r => new RegistrationDto(
            r.Id,
            r.TournamentId,
            r.PlayerId,
            r.Player.Code,
            r.Player.FullName,
            r.Player.Phone,
            r.Player.Club != null ? r.Player.Club.Name : null,
            r.Player.RankLevel,
            r.Status,
            r.WaitlistOrder,
            r.CreatedAt,
            r.ConfirmedAt,
            r.Version)).FirstAsync(ct);
}
