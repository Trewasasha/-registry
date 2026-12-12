using Doctors.Api.Data;

namespace Doctors.Api.DTO;

public sealed record TimeSlotResponse(
    Guid Id,
    Guid DoctorId,
    DateTime StartsAt,
    int DurationMinutes,
    SlotStatus Status
);