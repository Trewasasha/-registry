using Microsoft.EntityFrameworkCore;

namespace Appointment.Api.Data;

public static class DataExtension
{
    public static void AddAppointmentDb(this WebApplicationBuilder builder)
    {
        var connString = builder.Configuration.GetConnectionString("AppointmentDb")
                         ?? throw new InvalidOperationException(
                             "Строка подключения ConnectionStrings:AppointmentDb не задана " +
                             "(переменная окружения ConnectionStrings__AppointmentDb или user-secrets).");

        builder.Services.AddDbContext<AppointmentDbContext>(options =>
            options.UseNpgsql(connString));
    }

    public static void MigrateDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppointmentDbContext>().Database.Migrate();
    }
}