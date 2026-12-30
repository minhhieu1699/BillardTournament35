using Billiards.Application;
using Billiards.Domain;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Infrastructure;

public static class DbInitializer
{
    public static async Task SeedAsync(BilliardsDbContext db, IPasswordHasher passwords, bool seedDemoUsers, CancellationToken ct = default)
    {
        var roles = new (string Code, string Name)[]
        {
            (RoleCodes.SuperAdmin, RoleCodes.DisplayName(RoleCodes.SuperAdmin)),
            (RoleCodes.TournamentAdmin, RoleCodes.DisplayName(RoleCodes.TournamentAdmin)),
            (RoleCodes.Referee, RoleCodes.DisplayName(RoleCodes.Referee)),
            (RoleCodes.Viewer, RoleCodes.DisplayName(RoleCodes.Viewer))
        };

        foreach (var (code, name) in roles)
        {
            if (!await db.Roles.AnyAsync(r => r.Code == code, ct))
            {
                db.Roles.Add(new Role { Id = Guid.NewGuid(), Code = code, Name = name });
            }
        }
        await db.SaveChangesAsync(ct);
        await SeedRanksAsync(db, ct);

        if (!seedDemoUsers)
            return;

        await EnsureDemoUserAsync(db, passwords, "admin@billiards.local", "Admin123!", "Quản trị hệ thống", RoleCodes.SuperAdmin, ct);
        await EnsureDemoUserAsync(db, passwords, "organizer@billiards.local", "Organizer123!", "Ban tổ chức", RoleCodes.TournamentAdmin, ct);
        await EnsureDemoUserAsync(db, passwords, "referee@billiards.local", "Referee123!", "Trọng tài", RoleCodes.Referee, ct);
        await EnsureDemoUserAsync(db, passwords, "viewer@billiards.local", "Viewer123!", "Người xem", RoleCodes.Viewer, ct);
    }

    public static async Task SeedRanksAsync(BilliardsDbContext db, CancellationToken ct = default)
    {
        if (!await db.RankLevels.AnyAsync(ct))
        {
            var levels = new (string Code, string Name, decimal Seed, int Order)[]
            {
                (RankLevels.Beginner, "Mới chơi", 600m, 1),
                (RankLevels.Intermediate, "Trung cấp", 1000m, 2),
                (RankLevels.Advanced, "Khá", 1400m, 3),
                (RankLevels.Master, "Bậc thầy", 1800m, 4),
                (RankLevels.Professional, "Chuyên nghiệp", 2000m, 5)
            };
            foreach (var level in levels)
            {
                db.RankLevels.Add(new RankLevelConfig
                {
                    Id = Guid.NewGuid(),
                    Code = level.Code,
                    Name = level.Name,
                    SeedRating = level.Seed,
                    SortOrder = level.Order
                });
            }
        }

        if (!await db.ScoreRanks.AnyAsync(ct))
        {
            foreach (var band in RatingPolicy.DefaultBands)
            {
                db.ScoreRanks.Add(new ScoreRankConfig
                {
                    Id = Guid.NewGuid(),
                    Code = band.Code,
                    Name = band.Code,
                    MinRating = band.MinRating,
                    SortOrder = band.SortOrder
                });
            }
        }

        if (!await db.RankScoreRules.AnyAsync(ct))
        {
            foreach (var rule in RatingPolicy.DefaultScoreRules)
            {
                db.RankScoreRules.Add(new RankScoreRule
                {
                    Id = Guid.NewGuid(),
                    Relation = rule.Relation,
                    RankGap = rule.RankGap,
                    WinnerPoints = rule.WinnerPoints,
                    LoserPoints = rule.LoserPoints
                });
            }
        }

        await db.SaveChangesAsync(ct);
    }

    public static Task SeedAdminAsync(BilliardsDbContext db, IPasswordHasher passwords, string email, string password, CancellationToken ct = default) =>
        EnsureDemoUserAsync(db, passwords, email.Trim().ToLowerInvariant(), password, "Quản trị hệ thống", RoleCodes.SuperAdmin, ct);

    private static async Task EnsureDemoUserAsync(
        BilliardsDbContext db,
        IPasswordHasher passwords,
        string email,
        string password,
        string fullName,
        string roleCode,
        CancellationToken ct)
    {
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            return;
        var role = await db.Roles.SingleAsync(r => r.Code == roleCode, ct);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = fullName,
            PasswordHash = passwords.Hash(password),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
    }
}
