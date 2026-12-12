namespace Appointment.Api.Infrastructure;

/// <summary>
/// Часы клиники. Время приёма (StartsAt) хранится по времени клиники (Омск, UTC+6),
/// поэтому «прошло / не прошло» нужно сравнивать именно с <see cref="Now"/>.
/// </summary>
public interface IClinicClock
{
    /// <summary>Текущее местное время клиники (Kind = Unspecified).
    /// Использовать для сравнения со StartsAt.</summary>
    DateTime Now { get; }

    /// <summary>Текущее UTC-время с Kind = Unspecified.
    /// Использовать для служебных полей (UpdatedAt) — как и default now() для CreatedAt.
    /// Npgsql не принимает DateTime с Kind = Utc для колонки timestamp.</summary>
    DateTime UtcNow { get; }
}

public class ClinicClock(TimeProvider timeProvider) : IClinicClock
{
    // Омск — UTC+6, без перехода на летнее время.
    private static readonly TimeSpan ClinicOffset = TimeSpan.FromHours(6);

    public DateTime Now =>
        DateTime.SpecifyKind(
            timeProvider.GetUtcNow().UtcDateTime + ClinicOffset,
            DateTimeKind.Unspecified);

    public DateTime UtcNow =>
        DateTime.SpecifyKind(
            timeProvider.GetUtcNow().UtcDateTime,
            DateTimeKind.Unspecified);
}