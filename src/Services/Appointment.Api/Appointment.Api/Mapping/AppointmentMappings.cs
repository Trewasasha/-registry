using System.Linq.Expressions;
using Appointment.Api.DTO;

namespace Appointment.Api.Mapping;

public static class AppointmentMappings
{
    /// <summary>
    /// Проекция для запросов EF Core: .Select(AppointmentMappings.Projection).
    /// Выбираются только нужные колонки, сущность не отслеживается.
    /// </summary>
    public static readonly Expression<Func<Data.Appointment, AppointmentResponse>> Projection =
        a => new AppointmentResponse(
            a.Id,
            a.PatientId,
            a.DoctorId,
            a.SlotId,
            a.StartsAt,
            a.Status,
            a.CancellationReason,
            a.CancelledBy,
            a.CreatedAt,
            a.CreatedBy,
            a.UpdatedAt,
            a.UpdatedBy,
            a.RescheduledFromId);

    private static readonly Func<Data.Appointment, AppointmentResponse> Compiled =
        Projection.Compile();

    /// <summary>Для уже загруженной сущности.</summary>
    public static AppointmentResponse ToResponse(this Data.Appointment appointment) =>
        Compiled(appointment);
}