namespace Appointment.Api.Infrastructure;

/// <summary>
/// Коды ошибок Appointment.Api. Когда добавите их в Registry.Contracts.ErrorCodes,
/// этот класс можно удалить, а использования заменить на ErrorCodes.
/// </summary>
public static class AppointmentErrorCodes
{
    public const string AppointmentNotFound = "APPOINTMENT_NOT_FOUND";
    public const string InvalidStatusTransition = "INVALID_STATUS_TRANSITION";
    public const string ValidationError = "VALIDATION_ERROR";
}