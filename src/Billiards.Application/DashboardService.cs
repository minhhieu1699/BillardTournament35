using Billiards.Domain;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class DashboardService
{
    private readonly IAppDbContext _db;
    private readonly TournamentService _tournaments;

    public DashboardService(IAppDbContext db, TournamentService tournaments)
    {
        _db = db;
        _tournaments = tournaments;
    }

    public async Task<DashboardDto> GetAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var total = await _db.Tournaments.CountAsync(ct);
        var draft = await _db.Tournaments.CountAsync(t => t.Status == TournamentStatus.Draft, ct);
        var openCount = await _db.Tournaments.CountAsync(t => t.Status == TournamentStatus.RegistrationOpen, ct);
        var upcoming = await _db.Tournaments.CountAsync(t => t.Status == TournamentStatus.RegistrationClosed && t.StartDate >= today, ct);
        var live = await _db.Tournaments.CountAsync(t => t.Status == TournamentStatus.InProgress, ct);
        var done = await _db.Tournaments.CountAsync(t => t.Status == TournamentStatus.Completed, ct);
        var players = await _db.Players.CountAsync(ct);
        var pending = await _db.Registrations.CountAsync(r => r.Status == RegistrationStatus.Pending, ct);
        var confirmed = await _db.Registrations.CountAsync(r => r.Status == RegistrationStatus.Confirmed || r.Status == RegistrationStatus.Paid, ct);
        var waitlisted = await _db.Registrations.CountAsync(r => r.Status == RegistrationStatus.Waitlisted, ct);
        var active = await _tournaments.ListAsync(new TournamentQuery(null, TournamentStatus.InProgress, null, 1, 5), ct);
        var open = await _tournaments.ListAsync(new TournamentQuery(null, TournamentStatus.RegistrationOpen, null, 1, 5), ct);
        var spotlight = active.Items.Concat(open.Items).Take(5).ToArray();

        return new DashboardDto(
            total,
            draft,
            openCount,
            upcoming,
            live,
            done,
            players,
            pending,
            confirmed,
            waitlisted,
            spotlight);
    }
}
