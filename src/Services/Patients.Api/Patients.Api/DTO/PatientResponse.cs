namespace Patients.Api.DTO;

public record PatientResponse(
    
    Guid Id,
    string FirstName,
    string LastName,
    string MiddleName,
    DateOnly BirthDate,
    string PoliceNumber,
    string PhoneNumber
    
    );