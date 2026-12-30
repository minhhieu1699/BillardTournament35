using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class NotificationService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;

    public NotificationService(IAppDbContext db, ICurrentUser current)
    {
        _db = db;
        _current = current;
    }

    public async Task<IReadOnlyList<NotificationDto>> ListAsync(Guid? playerId, bool unreadOnly, CancellationToken ct)
    {
        var userId = _current.UserId ?? throw new AppException(401, "Cần đăng nhập.");
        var query = _db.Notifications.AsQueryable();
        if (playerId is Guid pid)
            query = query.Where(n => n.PlayerId == pid);
        else
            query = query.Where(n => n.UserId == userId);
        if (unreadOnly)
            query = query.Where(n => !n.IsRead);

        return await query
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .Select(n => new NotificationDto(n.Id, n.Title, n.Body, n.IsRead, n.CreatedAt, n.PlayerId))
            .ToListAsync(ct);
    }

    public async Task MarkReadAsync(Guid id, CancellationToken ct)
    {
        var userId = _current.UserId ?? throw new AppException(401, "Cần đăng nhập.");
        var note = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy thông báo.");
        if (note.UserId is Guid owner && owner != userId)
            throw new AppException(403, "Không thể cập nhật thông báo của người khác.");
        note.IsRead = true;
        await _db.SaveChangesAsync(ct);
    }
}
