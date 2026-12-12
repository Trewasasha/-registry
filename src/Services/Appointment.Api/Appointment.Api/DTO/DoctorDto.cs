namespace Appointment.Api.DTO;

public record DoctorDto(
    Guid Id,
    string LastName,
    string FirstName,
    string? MiddleName,
    Guid? SpecialtyId,
    string SpecialtyName,
    string? Cabinet,
    DoctorStatus Status);

public enum DoctorStatus
{
    Active = 0,
    OnVacation = 1,
    Dismissed = 2
}