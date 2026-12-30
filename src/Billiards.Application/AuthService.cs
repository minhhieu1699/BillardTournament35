using Billiards.Domain;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Billiards.Application;

public class AuthService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _passwords;
    private readonly IValidator<LoginRequest> _validator;

    public AuthService(IAppDbContext db, IPasswordHasher passwords, IValidator<LoginRequest> validator)
    {
        _db = db;
        _passwords = passwords;
        _validator = validator;
    }

    public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        await _validator.EnsureAsync(request, ct);
        var email = ServiceSupport.Email(request.Email);
        var user = await _db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null || !user.IsActive || !_passwords.Verify(request.Password, user.PasswordHash))
            throw new AppException(401, "Email hoặc mật khẩu không đúng.");

        var roles = user.UserRoles.Select(ur => ur.Role.Code).Distinct().OrderBy(r => r).ToArray();
        return new LoginResult(user.Id, user.Email, user.FullName, roles);
    }

    public async Task<MeDto> MeAsync(Guid userId, CancellationToken ct)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new AppException(401, "Phiên đăng nhập không còn hợp lệ.");

        var unread = await _db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);
        var roles = user.UserRoles.Select(ur => ur.Role.Code).Distinct().OrderBy(r => r).ToArray();
        return new MeDto(user.Id, user.Email, user.FullName, roles, unread);
    }
}
