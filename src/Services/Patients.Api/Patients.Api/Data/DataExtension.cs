using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Patients.Api.Data;

public static class DataExtension
{
    public static void AddPatientsDb(this WebApplicationBuilder builder)
    {
        var connString = builder.Configuration.GetConnectionString("PatientDb")
            ?? throw new InvalidOperationException(
                "Строка подключения ConnectionStrings:PatientDb не задана " +
                "(переменная окружения ConnectionStrings__PatientDb или user-secrets).");

        builder.Services.AddDbContext<PatientsDbContext>(options =>
            options.UseNpgsql(connString)
                // Снимок модели в Migrations/ написан вручную: после установки dotnet-ef выполните
                // `dotnet ef migrations add Check` — миграция должна получиться пустой, затем удалите её (`migrations remove`)
                // и уберите эту строку.
                .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));
    }

    public static void MigrateDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<PatientsDbContext>().Database.Migrate();
    }
}
