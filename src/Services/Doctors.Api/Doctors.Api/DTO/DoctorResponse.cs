using Doctors.Api.Data;

namespace Doctors.Api.DTO;

public record DoctorResponse(
    Guid Id,
    string LastName,
    string FirstName,
    string? MiddleName,
    Guid? SpecialtyId,
    string SpecialtyName,
    string? Cabinet,
    DoctorStatus Status
    );