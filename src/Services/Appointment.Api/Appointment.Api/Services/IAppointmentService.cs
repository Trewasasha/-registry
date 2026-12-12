using Appointment.Api.DTO;

namespace Appointment.Api.Services;

public interface IAppointmentService
{
    // ---------- Создание ----------

    Task<AppointmentResponse> CreateAsync(
        CreateAppointmentRequest request,
        Guid userId,
        string accessToken,
        CancellationToken cancellationToken);

    // ---------- Чтение ----------

    Task<AppointmentResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<PagedResult<AppointmentResponse>> GetAllAsync(
        AppointmentSearchParams search,
        CancellationToken cancellationToken);

    /// <summary>История записей пациента. PatientId из search игнорируется.</summary>
    Task<PagedResult<AppointmentResponse>> GetByPatientAsync(
        Guid patientId,
        AppointmentSearchParams search,
        CancellationToken cancellationToken);

    /// <summary>Записи врача. DoctorId из search игнорируется.</summary>
    Task<PagedResult<AppointmentResponse>> GetByDoctorAsync(
        Guid doctorId,
        AppointmentSearchParams search,
        CancellationToken cancellationToken);

    // ---------- Изменение статуса ----------

    Task<AppointmentResponse> ConfirmAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken);

    Task<AppointmentResponse> CancelAsync(
        Guid id,
        CancelRequest request,
        Guid userId,
        string accessToken,
        CancellationToken cancellationToken);

    Task<AppointmentResponse> RescheduleAsync(
        Guid id,
        RescheduleRequest request,
        Guid userId,
        string accessToken,
        CancellationToken cancellationToken);

    Task<AppointmentResponse> CompleteAsync(
        Guid id,
        Guid userId,
        string accessToken,
        CancellationToken cancellationToken);

    Task<AppointmentResponse> MarkNoShowAsync(
        Guid id,
        Guid userId,
        string accessToken,
        CancellationToken cancellationToken);
}