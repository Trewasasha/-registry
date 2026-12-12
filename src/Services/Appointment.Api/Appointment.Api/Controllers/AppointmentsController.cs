
using Appointment.Api.DTO;
using Appointment.Api.Infrastructure;
using Appointment.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Registry.Contracts.Api;
using Registry.Contracts.Security;

// TODO: добавьте using для RegistryRoles и ClaimsExtensions (GetUserId)
// — Rider подскажет по Alt+Enter, как в Doctors.Api.

namespace Appointment.Api.Controllers;

[ApiController]
[Route("api/v1/appointments")]
[Authorize] // чтение — любой авторизованный пользователь
public class AppointmentsController(IAppointmentService appointmentService)
    : ControllerBase
{
    // ClaimsExtensions.GetUserId() возвращает Guid?, а сервис требует Guid.
    // С [Authorize] и валидным JWT claim "sub" присутствует всегда.
    private Guid CurrentUserId =>
        User.GetUserId()
        ?? throw new InvalidOperationException(
            "В токене отсутствует идентификатор пользователя (claim sub).");

    // ---------- Чтение ----------

    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await appointmentService.GetByIdAsync(id, cancellationToken);

        return Ok(ApiResponse<AppointmentResponse>.Ok(result));
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] AppointmentSearchParams search,
        CancellationToken cancellationToken)
    {
        var result = await appointmentService.GetAllAsync(search, cancellationToken);

        return Ok(ApiResponse<PagedResult<AppointmentResponse>>.Ok(result));
    }

    [HttpGet("by-patient/{patientId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByPatient(
        Guid patientId,
        [FromQuery] AppointmentSearchParams search,
        CancellationToken cancellationToken)
    {
        var result = await appointmentService.GetByPatientAsync(
            patientId, search, cancellationToken);

        return Ok(ApiResponse<PagedResult<AppointmentResponse>>.Ok(result));
    }

    [HttpGet("by-doctor/{doctorId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByDoctor(
        Guid doctorId,
        [FromQuery] AppointmentSearchParams search,
        CancellationToken cancellationToken)
    {
        var result = await appointmentService.GetByDoctorAsync(
            doctorId, search, cancellationToken);

        return Ok(ApiResponse<PagedResult<AppointmentResponse>>.Ok(result));
    }

    // ---------- Создание ----------

    [HttpPost]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Create(
        [FromBody] CreateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await appointmentService.CreateAsync(
            request,
            CurrentUserId,
            HttpContext.GetAccessToken(),
            cancellationToken);

        // Без Location: Gateway не переписывает заголовок внутреннего сервиса.
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<AppointmentResponse>.Ok(result));
    }

    // ---------- Изменение статуса ----------

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Confirm(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await appointmentService.ConfirmAsync(
            id, CurrentUserId, cancellationToken);

        return Ok(ApiResponse<AppointmentResponse>.Ok(result));
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Cancel(
        Guid id,
        [FromBody] CancelRequest request,
        CancellationToken cancellationToken)
    {
        var result = await appointmentService.CancelAsync(
            id,
            request,
            CurrentUserId,
            HttpContext.GetAccessToken(),
            cancellationToken);

        return Ok(ApiResponse<AppointmentResponse>.Ok(result));
    }

    [HttpPost("{id:guid}/reschedule")]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Reschedule(
        Guid id,
        [FromBody] RescheduleRequest request,
        CancellationToken cancellationToken)
    {
        // Возвращается НОВАЯ запись (Pending, RescheduledFromId = id).
        var result = await appointmentService.RescheduleAsync(
            id,
            request,
            CurrentUserId,
            HttpContext.GetAccessToken(),
            cancellationToken);

        return Ok(ApiResponse<AppointmentResponse>.Ok(result));
    }

    [HttpPost("{id:guid}/complete")]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Complete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await appointmentService.CompleteAsync(
            id,
            CurrentUserId,
            HttpContext.GetAccessToken(),
            cancellationToken);

        return Ok(ApiResponse<AppointmentResponse>.Ok(result));
    }

    [HttpPost("{id:guid}/no-show")]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> MarkNoShow(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await appointmentService.MarkNoShowAsync(
            id,
            CurrentUserId,
            HttpContext.GetAccessToken(),
            cancellationToken);

        return Ok(ApiResponse<AppointmentResponse>.Ok(result));
    }
}
