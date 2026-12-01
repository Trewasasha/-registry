using Identity.Api.Contracts.Auth;
using Identity.Api.Data;
using Identity.Api.Helpers;
using Microsoft.EntityFrameworkCore;
using Registry.Contracts.Api;

namespace Identity.Api.Services;

public sealed class AuthService(
    IdentityDbContext db,
    ITokenService tokenService,
    PasswordHelper passwordHelper,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var username = UsernameNormalizer.Normalize(request.Username);

        var user = await db.Users.Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

        // Пароль проверяется всегда (даже для неизвестного логина), сообщение одинаково —
        // нельзя определить, существует ли учётная запись.
        var passwordOk = passwordHelper.VerifyPassword(request.Password, user?.PasswordHash);

        if (user is null || !passwordOk)
        {
            logger.LogWarning("Неудачная попытка входа для логина {Username}", username);
            throw new UnauthorizedException(ErrorCodes.InvalidCredentials, "Неверный логин или пароль.");
        }

        if (!user.IsActive)
        {
            logger.LogWarning("Попытка входа заблокированного пользователя {UserId}", user.Id);
            throw new UnauthorizedException(ErrorCodes.AccountBlocked, "Учётная запись заблокирована.");
        }

        var token = tokenService.GenerateToken(user);
        logger.LogInformation("Успешный вход пользователя {UserId}", user.Id);

        return new LoginResponse(token.Value, "Bearer", token.ExpiresAtUtc, user.Role.Name);
    }
}
