namespace Patients.Api.DTO;

public sealed record PatientResponse(
    Guid Id,
    string LastName,
    string FirstName,
    string? MiddleName,
    DateOnly BirthDate,
    string? Phone,
    string? PolicyNumber);
