using System.ComponentModel.DataAnnotations;
using Registry.Contracts.Appointments;

namespace Appointment.Api.DTO;

// врач и время берутся из слота, а не от клиента
public record CreateAppointmentRequest(
    [Required] Guid? PatientId,
    [Required] Guid? SlotId);

public record RescheduleRequest(
    [Required] Guid? NewSlotId);

public record CancelRequest(
    [Required] CancelInitiator? CancelledBy,
    [MaxLength(100)] string? Reason);

public record AppointmentResponse(
    Guid Id,
    Guid PatientId,
    Guid DoctorId,
    Guid SlotId,
    DateTime StartsAt,
    AppointmentStatus Status,
    string? CancellationReason,
    CancelInitiator? CancelledBy,
    DateTime CreatedAt,
    Guid CreatedBy,
    DateTime? UpdatedAt,
    Guid? UpdatedBy,
    Guid? RescheduledFromId);

public class AppointmentSearchParams
{
    public Guid? DoctorId { get; set; }
    public Guid? PatientId { get; set; }
    public AppointmentStatus? Status { get; set; }
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }

    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}