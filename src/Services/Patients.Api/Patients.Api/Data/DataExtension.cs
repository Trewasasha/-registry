using Microsoft.EntityFrameworkCore;

namespace Patients.Api.Data;

public static class DataExtension
{
    // Регистрация DbContext
    public static void AddPatientsDb(this WebApplicationBuilder builder)
    {
        var connString = builder.Configuration.GetConnectionString("patientDb");

        builder.Services.AddDbContext<PatientsDbContext>(options =>
            options.UseNpgsql(connString));
    }

    public static void MigrateDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        
        var dbContext = scope.ServiceProvider.GetRequiredService<PatientsDbContext>();
        
        dbContext.Database.Migrate();
    }
}