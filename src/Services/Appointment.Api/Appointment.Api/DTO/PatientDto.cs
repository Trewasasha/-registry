namespace Appointment.Api.DTO;

public record PatientDto(
    Guid Id,
    string LastName,
    string FirstName,
    string? MiddleName,
    DateOnly BirthDate,
    string? Phone,
    string? PolicyNumber);