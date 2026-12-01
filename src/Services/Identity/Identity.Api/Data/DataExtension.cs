using Identity.Api.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Registry.Contracts.Security;

namespace Identity.Api.Data;

public static class DataExtension
{
    public static void AddIdentityDb(this WebApplicationBuilder builder)
    {
        var connString = builder.Configuration.GetConnectionString("IdentityDb")
            ?? throw new InvalidOperationException(
                "Строка подключения ConnectionStrings:IdentityDb не задана " +
                "(переменная окружения ConnectionStrings__IdentityDb или user-secrets).");

        builder.Services.AddDbContext<IdentityDbContext>(options =>
            options.UseNpgsql(connString)
                // Снимок модели в Migrations/ написан вручную: после установки dotnet-ef выполните
                // `dotnet ef migrations add Check` — миграция должна получиться пустой, затем удалите её (`migrations remove`)
                // и уберите эту строку.
                .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));
    }

    public static void MigrateDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.Migrate();
    }

    /// <summary>
    /// Создаёт справочник ролей и (при наличии пароля в конфигурации Seed:AdminPassword) первого администратора.
    /// Пароль по умолчанию в коде не хранится.
    /// </summary>
    public static void SeedDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var passwordHelper = scope.ServiceProvider.GetRequiredService<PasswordHelper>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");

        (string Name, string Description)[] roles =
        [
            (RegistryRoles.Administrator, "Управление учётными записями, ролями и настройками"),
            (RegistryRoles.RegistryEmployee, "Регистрация пациентов, запись на приём"),
            (RegistryRoles.ScheduleManager, "Управление расписанием врачей"),
            (RegistryRoles.Manager, "Руководитель: просмотр отчётов и статистики")
        ];

        foreach (var (name, description) in roles)
        {
            if (!db.Roles.Any(r => r.Name == name))
            {
                db.Roles.Add(new Role { Name = name, Description = description });
            }
        }

        db.SaveChanges();

        if (db.Users.Any(u => u.Role.Name == RegistryRoles.Administrator))
        {
            return;
        }

        var adminPassword = app.Configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword) || adminPassword.Length < 8)
        {
            logger.LogWarning("Администратор не создан: задайте Seed:AdminPassword (не короче 8 символов).");
            return;
        }

        var adminRole = db.Roles.First(r => r.Name == RegistryRoles.Administrator);
        var adminName = UsernameNormalizer.Normalize(app.Configuration["Seed:AdminUsername"] ?? "admin");

        db.Users.Add(new User
        {
            Username = adminName,
            PasswordHash = passwordHelper.HashPassword(adminPassword),
            RoleId = adminRole.Id,
            IsActive = true
        });
        db.SaveChanges();

        logger.LogInformation("Создан первый администратор {Username}", adminName);
    }
}
