namespace Patients.Api.DTO;

public static class ErrorCodes
{
    public const string InvalidRequest = "INVALID_REQUEST";
    public const string InvalidPatient = "INVALID_PATIENT";
    public const string InvalidPatientId = "INVALID_PATIENT_ID";
    public const string PatientNotFound = "PATIENT_NOT_FOUND";
    public const string PatientAlreadyExists = "PATIENT_ALREADY_EXISTS";
    public const string InternalError = "INTERNAL_ERROR";
    public const string PatientAlreadyActive = "PATIENT_ALREADY_ACTIVE";
    public const string PatientNotActive = "PATIENT_NOT_ACTIVE";
    public const string PatientNotDeleted = "PATIENT_NOT_DELETED";
    public const string PatientDeleted = "PATIENT_DELETED";

}