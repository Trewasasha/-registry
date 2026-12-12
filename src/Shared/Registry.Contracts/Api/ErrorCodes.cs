namespace Registry.Contracts.Api;

/// <summary>Коды ошибок, общие для всех сервисов.</summary>
public static class ErrorCodes
{
    // Общие
    public const string InvalidRequest = "INVALID_REQUEST";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string TooManyRequests = "TOO_MANY_REQUESTS";
    public const string InternalError = "INTERNAL_ERROR";
    public const string ServiceUnavailable = "SERVICE_UNAVAILABLE";
    public const string ForeignKeyViolation = "FOREIGN_KEY_NOT_FOUND";

    // Identity
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string AccountBlocked = "ACCOUNT_BLOCKED";
    public const string UserNotFound = "USER_NOT_FOUND";
    public const string UserAlreadyExists = "USER_ALREADY_EXISTS";
    public const string RoleNotFound = "ROLE_NOT_FOUND";
    public const string OperationNotAllowed = "OPERATION_NOT_ALLOWED";

    // Patients
    public const string PatientNotFound = "PATIENT_NOT_FOUND";
    public const string PatientAlreadyExists = "PATIENT_ALREADY_EXISTS";
    
    //Doctor
    public const string SpecialtyNotFound = "SPECIALTY_NOT_FOUND";
    public const string SpecialtyAlreadyExists = "SPECIALTY_ALREADY_EXISTS";
    public const string SpecialtyInUse = "SPECIALTY_IN_USE";
    public const string DoctorNotFound = "DOCTOR_NOT_FOUND";
    public const string SlotNotFound = "SLOT_NOT_FOUND";
    public const string SlotOverlap = "SLOT_OVERLAP";
    public const string SlotNotAvailable = "SLOT_NOT_AVAILABLE";
    public const string SlotInPast = "SLOT_IN_PAST";
    
    // Appointment
    public const string AppointmentNotFound = "APPOINTMENT_NOT_FOUND";
    public const string AppointmentInvalidState = "APPOINTMENT_INVALID_STATE";
    public const string AppointmentInPast = "APPOINTMENT_IN_PAST";
}
