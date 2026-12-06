using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Doctors.Api.Data;

public static class DataExtension
{
    public static void AddDoctorsDb(this WebApplicationBuilder builder)
    {
        var connString = builder.Configuration.GetConnectionString("DoctorDb")
                         ?? throw new InvalidOperationException(
                             "Строка подключения ConnectionStrings:DoctorDb не задана " +
                             "(переменная окружения ConnectionStrings__DoctorDb или user-secrets).");

        builder.Services.AddDbContext<DoctorDbContext>(options =>
            options.UseNpgsql(connString));
    }

    public static void MigrateDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<DoctorDbContext>().Database.Migrate();
    }
}