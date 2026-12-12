using Microsoft.Extensions.Configuration;

namespace Doctors.Api.Services;

/// <summary>Текущее местное время поликлиники (Kind = Unspecified, как в колонке starts_at).</summary>
public interface IClinicClock
{
    DateTime Now { get; }
}

public sealed class ClinicClock : IClinicClock
{
    private readonly TimeZoneInfo _zone;

    public ClinicClock(IConfiguration configuration)
    {
        var id = configuration["Clinic:TimeZone"] ?? "Asia/Omsk";
        try
        {
            _zone = TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            // в контейнере может не быть tzdata; Омск без перехода на летнее время, UTC+6
            _zone = TimeZoneInfo.CreateCustomTimeZone("Clinic", TimeSpan.FromHours(6), "Clinic", "Clinic");
        }
    }

    public DateTime Now => DateTime.SpecifyKind(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _zone), DateTimeKind.Unspecified);
}