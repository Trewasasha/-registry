namespace Appointment.Api.DTO;

public record TimeSlotDto(
    Guid Id,
    Guid DoctorId,
    DateTime StartsAt,
    int DurationMinutes,
    SlotStatus Status);

public enum SlotStatus
{
    Available = 0,
    Booked = 1,
    Blocked = 2,
    Closed = 3
}