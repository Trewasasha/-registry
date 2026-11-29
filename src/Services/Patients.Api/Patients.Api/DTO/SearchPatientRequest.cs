namespace Patients.Api.DTO;

public record SearchPatientRequest(
    string SearchString,
    string PoliceNumber,
    DateOnly? BirthDate
    );