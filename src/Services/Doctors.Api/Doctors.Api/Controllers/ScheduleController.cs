
using Doctors.Api.DTO;
using Doctors.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Registry.Contracts.Api;
using Registry.Contracts.Security;

namespace Doctors.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/schedule")]
public class ScheduleController(IScheduleService scheduleService) : ControllerBase
{
    [HttpPost("generate")]
    [Authorize(Roles = RegistryRoles.AdministratorOrScheduleManager)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GenerateSchedule(ScheduleGenerationRequest request,
        CancellationToken cancellationToken)
    {
        var count = await scheduleService.GenerateScheduleAsync(request, cancellationToken);
        return Ok(ApiResponse<int>.Ok(count));
    }

    [HttpPost("slots")]
    [Authorize(Roles = RegistryRoles.AdministratorOrScheduleManager)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddSlot(TimeSlotRequest request, CancellationToken cancellationToken)
    {
        var slot = await scheduleService.AddSlotAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetSlot), new { slotId = slot.Id }, ApiResponse<TimeSlotResponse>.Ok(slot));
    }

    [HttpGet("slots/{slotId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSlot(Guid slotId, CancellationToken cancellationToken)
    {
        var slot = await scheduleService.GetSlotByIdAsync(slotId, cancellationToken);
        return Ok(ApiResponse<TimeSlotResponse>.Ok(slot));
    }

    // все слоты врача за день в любых статусах
    [HttpGet("slots")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSlotsByDate(
        [FromQuery] AvailableSlotsRequest request, CancellationToken cancellationToken)
    {
        var slots = await scheduleService.GetSlotsByDateAsync(request, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TimeSlotResponse>>.Ok(slots));
    }

    [HttpGet("available")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvailableSlots(
        [FromQuery] AvailableSlotsRequest request, CancellationToken cancellationToken)
    {
        var slots = await scheduleService.GetAvailableSlotsAsync(request, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TimeSlotResponse>>.Ok(slots));
    }

    // ---- ручная корректировка (шаг 8) ----

    [HttpPut("slots/{slotId:guid}")]
    [Authorize(Roles = RegistryRoles.AdministratorOrScheduleManager)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateSlot(Guid slotId, SlotUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var slot = await scheduleService.UpdateSlotAsync(slotId, request, cancellationToken);
        return Ok(ApiResponse<TimeSlotResponse>.Ok(slot));
    }

    [HttpPost("slots/{slotId:guid}/block")]
    [Authorize(Roles = RegistryRoles.AdministratorOrScheduleManager)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BlockSlot(Guid slotId, CancellationToken cancellationToken)
    {
        var slot = await scheduleService.BlockSlotAsync(slotId, cancellationToken);
        return Ok(ApiResponse<TimeSlotResponse>.Ok(slot));
    }

    [HttpPost("slots/{slotId:guid}/unblock")]
    [Authorize(Roles = RegistryRoles.AdministratorOrScheduleManager)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UnblockSlot(Guid slotId, CancellationToken cancellationToken)
    {
        var slot = await scheduleService.UnblockSlotAsync(slotId, cancellationToken);
        return Ok(ApiResponse<TimeSlotResponse>.Ok(slot));
    }

    [HttpDelete("slots/{slotId:guid}")]
    [Authorize(Roles = RegistryRoles.AdministratorOrScheduleManager)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteSlot(Guid slotId, CancellationToken cancellationToken)
    {
        await scheduleService.DeleteSlotAsync(slotId, cancellationToken);
        return NoContent();
    }

    // ---- для Appointment Service ----

    [HttpPost("slots/{slotId:guid}/book")]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> BookSlot(Guid slotId, CancellationToken cancellationToken)
    {
        var slot = await scheduleService.BookSlotAsync(slotId, cancellationToken);
        return Ok(ApiResponse<TimeSlotResponse>.Ok(slot));
    }

    [HttpPost("slots/{slotId:guid}/release")]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReleaseSlot(Guid slotId, CancellationToken cancellationToken)
    {
        var slot = await scheduleService.ReleaseSlotAsync(slotId, cancellationToken);
        return Ok(ApiResponse<TimeSlotResponse>.Ok(slot));
    }

    // ---- обслуживание (шаг 11) ----

    // то же, что делает фоновая задача; удобно для проверки и ручного запуска
    [HttpPost("close-past")]
    [Authorize(Roles = RegistryRoles.Administrator)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> ClosePastSlots(CancellationToken cancellationToken)
    {
        var count = await scheduleService.ClosePastSlotsAsync(cancellationToken);
        return Ok(ApiResponse<int>.Ok(count));
    }
    
    [HttpPost("slots/{slotId:guid}/close")]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CloseSlot(
        Guid slotId,
        CancellationToken cancellationToken)
    {
        var slot = await scheduleService.CloseSlotAsync(
            slotId,
            cancellationToken);

        return Ok(ApiResponse<TimeSlotResponse>.Ok(slot));
    }
}
