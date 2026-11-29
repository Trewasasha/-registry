using Identity.Api.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Data;

public static class DataExtension
{
    public static void MigrateDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<IdentityDbContext>();
        dbContext.Database.Migrate();
    }

    public static void AddIdentityDb(this WebApplicationBuilder builder)
    {
        var connString = builder.Configuration.GetConnectionString("identityDb");
        
        builder.Services.AddDbContext<IdentityDbContext>(options =>
            options.UseNpgsql(connString));
    }

    public static void SeedDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var passwordHelpers = scope.ServiceProvider.GetRequiredService<PasswordHelper>();

        if (!dbContext.Roles.Any())
        {
            dbContext.Roles.AddRange(
                new Role {Name = "Administrator", Description = "Администратор системы"},
                new Role {Name = "RegistryEmployee", Description = "Сотрудник регистратуры"},
                new Role {Name = "ScheduleManager", Description = "Ответственный за расписание"},
                new Role {Name = "Manager", Description = "Менеджер"}
                );
            dbContext.SaveChanges();
        }

        if (!dbContext.Users.Any())
        {
            var adminRole = dbContext.Roles.First(r => r.Name == "Administrator");

            dbContext.Users.Add(new User
            {
                Username = "admin",
                PasswordHash = passwordHelpers.HashPassword("admin"),
                RoleId = adminRole.Id,
                IsActive = true
            });
            dbContext.SaveChanges();
        }
    }
    
}