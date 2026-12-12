using Doctors.Api.DTO;
using Doctors.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Registry.Contracts.Api;
using Registry.Contracts.Security;

namespace Doctors.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/doctors")]
public class DoctorController(IDoctorService doctorService): ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var doctor = await doctorService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<DoctorResponse>.Ok(doctor));
    }

    [HttpPost]
    [Authorize(Roles = RegistryRoles.AdministratorOrScheduleManager)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(DoctorRequest request, CancellationToken cancellationToken)
    {
        var doctor = await doctorService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = doctor.Id }, ApiResponse<DoctorResponse>.Ok(doctor));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RegistryRoles.AdministratorOrScheduleManager)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, DoctorRequest request, CancellationToken cancellationToken)
    {
        var doctor = await doctorService.UpdateAsync(id, request, cancellationToken);
        return Ok(ApiResponse<DoctorResponse>.Ok(doctor));
    }

    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = RegistryRoles.AdministratorOrScheduleManager)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateStatus(Guid id, DoctorStatusRequest request, CancellationToken cancellationToken)
    {
        var doctor = await doctorService.UpdateStatusAsync(id, request, cancellationToken);
        return Ok(ApiResponse<DoctorResponse>.Ok(doctor));
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<DoctorResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search(
        [FromQuery] DoctorSearchParams searchParams, CancellationToken cancellationToken)
    {
        var result = await doctorService.SearchAsync(searchParams, cancellationToken);

        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();

        return Ok(ApiResponse<IReadOnlyList<DoctorResponse>>.Ok(result.Items));
    }
}