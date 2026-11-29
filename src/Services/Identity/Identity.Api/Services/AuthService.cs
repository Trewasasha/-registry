using System.Diagnostics;
using Identity.Api.Contracts.Auth;
using Identity.Api.Data;
using Identity.Api.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Services;

public class AuthService(IdentityDbContext identityDbContext, 
    ITokenService tokenService,
    PasswordHelper passwordHelper) : IAuthService
{
    
    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var user = await ValidateUserCredentialsAsync(request.Username, request.Password);
        // Нужно создать метод для генерации JWT 
        string tempAccessToken = tokenService.GenerateToken(user);
        
        LoginResponse userResponse = new LoginResponse(
            AccessToken: tempAccessToken,
            Role: user.Role.Name
            );
        
        return userResponse;
    }

    public async Task<LoginResponse> RegisterAsync(RegisterRequest request)
    {
        // тип данных Role
        var defaultRole = await identityDbContext.Roles.FirstOrDefaultAsync(x => x.Name == "RegistryEmployee") ?? 
                          throw new InvalidOperationException("Роль по умолчанию не найдена");
        
        if (await identityDbContext.Users.AnyAsync(u => u.Username == request.Username))
        {
            throw new InvalidOperationException("Пользователь с таким логином уже есть");
        }

        User user = new User
        {
            Username = request.Username,
            PasswordHash = passwordHelper.HashPassword(request.Password),
            RoleId = defaultRole.Id,
            IsActive = true
        };
        identityDbContext.Users.Add(user);
        await identityDbContext.SaveChangesAsync();
        
        var token = tokenService.GenerateToken(user);

        return new LoginResponse(
            AccessToken: token,
            Role: defaultRole.Name
            );
    }

    private async Task<User> ValidateUserCredentialsAsync(string username, string password)
    {
        
        var user = await identityDbContext.Users.Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Username == username);

        if (user == null)
        {
            throw new UnauthorizedAccessException("Неверный логин или пароль");
        }
        
        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("Учетная запись заблокирована");
        }

        if (!passwordHelper.VerifyPassword(password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Не верный логин или пароль!");
        }

        return user;
    }
}