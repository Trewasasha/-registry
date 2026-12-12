using Appointment.Api.Clients;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Appointment.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Поднимает Appointment.Api в памяти с реальной PostgreSQL из фикстуры.
/// Patients и Doctors заменяются на FakeInternalServices.
/// </summary>
public sealed class AppointmentApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    public FakeInternalServices Internal { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:AppointmentDb", connectionString);
        builder.UseSetting("JwtSetting:Key", TestTokens.Key);

        builder.ConfigureServices(services =>
        {
            services.AddHttpClient<PatientsClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new FakeHttpHandler(Internal));

            services.AddHttpClient<DoctorsClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new FakeHttpHandler(Internal));

            services.AddHttpClient<ScheduleClient>()
                .ConfigurePrimaryHttpMessageHandler(() => new FakeHttpHandler(Internal));
        });
    }
}