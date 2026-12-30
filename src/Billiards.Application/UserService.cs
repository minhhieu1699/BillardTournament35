using Billiards.Domain;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class UserService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _passwords;
    private readonly ICurrentUser _current;
    private readonly AuditRecorder _audit;
    private readonly IValidator<CreateUserRequest> _createValidator;
    private readonly IValidator<UpdateUserRequest> _updateValidator;

    public UserService(
        IAppDbContext db,
        IPasswordHasher passwords,
        ICurrentUser current,
        AuditRecorder audit,
        IValidator<CreateUserRequest> createValidator,
        IValidator<UpdateUserRequest> updateValidator)
    {
        _db = db;
        _passwords = passwords;
        _current = current;
        _audit = audit;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<IReadOnlyList<UserDto>> ListAsync(CancellationToken ct)
    {
        var users = await _db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);
        return users.Select(Map).ToArray();
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct)
    {
        await _createValidator.EnsureAsync(request, ct);
        var email = ServiceSupport.Email(request.Email);
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new AppException(409, "Email đã được dùng.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = _passwords.Hash(request.Password),
            FullName = request.FullName.Trim(),
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };
        await AssignRolesAsync(user, request.Roles, ct);
        _db.Users.Add(user);
        _audit.Add("user.create", "User", user.Id, null, $"Tạo tài khoản {user.Email}.");
        await _db.SaveChangesAsync(ct);
        return Map(user);
    }

    public async Task<UserDto> UpdateAsync(Guid id, UpdateUserRequest request, CancellationToken ct)
    {
        await _updateValidator.EnsureAsync(request, ct);
        var user = await _db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new AppException(404, "Không tìm thấy tài khoản.");

        if (!request.IsActive && _current.UserId == user.Id)
            throw new AppException(400, "Không thể tự khóa tài khoản đang đăng nhập.");

        var wasSuper = user.UserRoles.Any(ur => ur.Role.Code == RoleCodes.SuperAdmin);
        var willBeSuper = request.Roles.Contains(RoleCodes.SuperAdmin);
        if (wasSuper && (!willBeSuper || !request.IsActive))
            await EnsureAnotherSuperAdminAsync(user.Id, ct);

        user.FullName = request.FullName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        user.IsActive = request.IsActive;
        _db.UserRoles.RemoveRange(user.UserRoles);
        user.UserRoles.Clear();
        await AssignRolesAsync(user, request.Roles, ct);
        _audit.Add("user.update", "User", user.Id, null, $"Cập nhật tài khoản {user.Email}.");
        await _db.SaveChangesAsync(ct);
        return Map(user);
    }

    private async Task EnsureAnotherSuperAdminAsync(Guid userId, CancellationToken ct)
    {
        var other = await _db.UserRoles.AnyAsync(ur =>
            ur.UserId != userId
            && ur.Role.Code == RoleCodes.SuperAdmin
            && ur.User.IsActive, ct);
        if (!other)
            throw new AppException(400, "Hệ thống cần ít nhất một quản trị viên đang hoạt động.");
    }

    private async Task AssignRolesAsync(User user, IEnumerable<string> codes, CancellationToken ct)
    {
        var distinct = codes.Distinct().ToArray();
        var roles = await _db.Roles.Where(r => distinct.Contains(r.Code)).ToListAsync(ct);
        if (roles.Count != distinct.Length)
            throw new AppException(400, "Vai trò không hợp lệ.");

        foreach (var role in roles)
        {
            user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id, Role = role, User = user });
        }
    }

    private static UserDto Map(User user) => new(
        user.Id,
        user.Email,
        user.FullName,
        user.Phone,
        user.IsActive,
        user.UserRoles.Select(ur => ur.Role.Code).Distinct().OrderBy(r => r).ToArray(),
        user.CreatedAt);
}
