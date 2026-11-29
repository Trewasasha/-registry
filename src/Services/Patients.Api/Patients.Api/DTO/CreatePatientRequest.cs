using System.ComponentModel.DataAnnotations;

namespace Patients.Api.DTO;

public record CreatePatientRequest(
    [property: MaxLength(100)] string FirstName,
    [property: MaxLength(100)] string LastName,
    [property: MaxLength(100)] string? MiddleName,
    DateOnly BirthDate,
    [property: MaxLength(32)] string? PoliceNumber,
    [property: MaxLength(20)] string PhoneNumber);