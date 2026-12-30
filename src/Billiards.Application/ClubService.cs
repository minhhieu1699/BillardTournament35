using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class ClubService
{
    private readonly IAppDbContext _db;
    private readonly IValidator<UpsertClubRequest> _validator;

    public ClubService(IAppDbContext db, IValidator<UpsertClubRequest> validator)
    {
        _db = db;
        _validator = validator;
    }

    public async Task<IReadOnlyList<ClubDto>> ListAsync(CancellationToken ct)
    {
        return await _db.Clubs
            .OrderBy(c => c.Name)
            .Select(c => new ClubDto(c.Id, c.Name, c.City, c.Players.Count))
            .ToListAsync(ct);
    }

    public async Task<ClubDto> CreateAsync(UpsertClubRequest request, CancellationToken ct)
    {
        await _validator.EnsureAsync(request, ct);
        var name = request.Name.Trim();
        if (await _db.Clubs.AnyAsync(c => c.Name.ToLower() == name.ToLower(), ct))
            throw new AppException(409, "Câu lạc bộ đã tồn tại.");

        var club = new Domain.Club
        {
            Id = Guid.NewGuid(),
            Name = name,
            City = string.IsNullOrWhiteSpace(request.City) ? null : request.City.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        _db.Clubs.Add(club);
        await _db.SaveChangesAsync(ct);
        return new ClubDto(club.Id, club.Name, club.City, 0);
    }

    public async Task<ClubDto> UpdateAsync(Guid id, UpsertClubRequest request, CancellationToken ct)
    {
        await _validator.EnsureAsync(request, ct);
        var club = await _db.Clubs.Include(c => c.Players).FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy câu lạc bộ.");
        var name = request.Name.Trim();
        if (await _db.Clubs.AnyAsync(c => c.Id != id && c.Name.ToLower() == name.ToLower(), ct))
            throw new AppException(409, "Câu lạc bộ đã tồn tại.");
        club.Name = name;
        club.City = string.IsNullOrWhiteSpace(request.City) ? null : request.City.Trim();
        await _db.SaveChangesAsync(ct);
        return new ClubDto(club.Id, club.Name, club.City, club.Players.Count);
    }
}
