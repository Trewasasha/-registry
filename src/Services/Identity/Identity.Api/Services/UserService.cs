using Identity.Api.Contracts.Users;
using Identity.Api.Data;
using Identity.Api.Helpers;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registry.Contracts.Api;
using Registry.Contracts.Security;

namespace Identity.Api.Services;

/// <summary>
/// Управление учётными записями (ТЗ, п. 4.1.1.1 «User Management»): создание, смена роли,
/// блокировка/разблокировка. Каждое действие фиксируется в журнале с идентификатором администратора (аудит).
/// </summary>
public sealed class UserService(
    IdentityDbContext db,
    PasswordHelper passwordHelper,
    ILogger<UserService> logger) : IUserService
{
    public async Task<IReadOnlyList<UserResponse>> ListAsync(CancellationToken cancellationToken) =>
        await db.Users.AsNoTracking()
            .OrderBy(u => u.Username)
            .Select(u => new UserResponse(u.Id, u.Username, u.Role.Name, u.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, Guid? actorId, CancellationToken cancellationToken)
    {
        var username = UsernameNormalizer.Normalize(request.Username);
        var role = await FindRoleAsync(request.Role ?? RegistryRoles.RegistryEmployee, cancellationToken);

        if (await db.Users.AnyAsync(u => u.Username == username, cancellationToken))
        {
            throw new ConflictException(ErrorCodes.UserAlreadyExists, "Пользователь с таким логином уже существует.", "username");
        }

        var user = new User
        {
            Username = username,
            PasswordHash = passwordHelper.HashPassword(request.Password),
            RoleId = role.Id,
            IsActive = true
        };

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new ConflictException(ErrorCodes.UserAlreadyExists, "Пользователь с таким логином уже существует.", "username");
        }

        logger.LogInformation("Аудит: администратор {ActorId} создал пользователя {UserId} с ролью {Role}",
            actorId, user.Id, role.Name);

        return new UserResponse(user.Id, user.Username, role.Name, user.IsActive);
    }

    public async Task<UserResponse> ChangeRoleAsync(
        Guid userId, ChangeRoleRequest request, Guid? actorId, CancellationToken cancellationToken)
    {
        var user = await FindUserAsync(userId, cancellationToken);
        var role = await FindRoleAsync(request.Role, cancellationToken);

        if (userId == actorId && role.Name != RegistryRoles.Administrator)
        {
            throw new BadRequestException(ErrorCodes.OperationNotAllowed,
                "Администратор не может снять роль администратора с самого себя.");
        }

        var oldRole = user.Role.Name;
        user.RoleId = role.Id;
        user.Role = role;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Аудит: администратор {ActorId} изменил роль пользователя {UserId}: {OldRole} -> {NewRole}",
            actorId, user.Id, oldRole, role.Name);

        return new UserResponse(user.Id, user.Username, role.Name, user.IsActive);
    }

    public async Task<UserResponse> SetActiveAsync(
        Guid userId, bool isActive, Guid? actorId, CancellationToken cancellationToken)
    {
        if (!isActive && userId == actorId)
        {
            throw new BadRequestException(ErrorCodes.OperationNotAllowed,
                "Нельзя заблокировать собственную учётную запись.");
        }

        var user = await FindUserAsync(userId, cancellationToken);
        user.IsActive = isActive;
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Аудит: администратор {ActorId} {Action} пользователя {UserId}",
            actorId, isActive ? "разблокировал" : "заблокировал", user.Id);

        return new UserResponse(user.Id, user.Username, user.Role.Name, user.IsActive);
    }

    private async Task<User> FindUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
        ?? throw new NotFoundException(ErrorCodes.UserNotFound, "Пользователь не найден.");

    private async Task<Role> FindRoleAsync(string name, CancellationToken cancellationToken) =>
        await db.Roles.FirstOrDefaultAsync(r => r.Name == name, cancellationToken)
        ?? throw new BadRequestException(ErrorCodes.RoleNotFound, $"Роль «{name}» не найдена.", "role");

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: "23505" };
}
