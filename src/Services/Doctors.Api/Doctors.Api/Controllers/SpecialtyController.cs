using Doctors.Api.DTO;
using Doctors.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Registry.Contracts.Api;
using Registry.Contracts.Security;

namespace Doctors.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/specialties")]
public class SpecialtyController(ISpecialtyService specialtyService): ControllerBase
{
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Authorize(Roles = RegistryRoles.Administrator)]
    public async Task<IActionResult> CreateAsync(SpecialtyRequest specialtyRequest, CancellationToken cancellationToken)
    {
        var specialty = await specialtyService.CreateAsync(specialtyRequest, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = specialty.Id }, 
            ApiResponse<SpecialtyResponse>.Ok(specialty));
    }
    
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var specialty = await specialtyService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<SpecialtyResponse>.Ok(specialty));
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var specialties = await specialtyService.GetAllAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<SpecialtyResponse>>.Ok(specialties));
    }
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Authorize(Roles = RegistryRoles.Administrator)]
    public async Task<IActionResult> UpdateAsync(Guid id, SpecialtyRequest specialtyRequest,
        CancellationToken cancellationToken)
    {
        var specialty = await specialtyService.UpdateAsync(id, specialtyRequest, cancellationToken);
        return Ok(ApiResponse<SpecialtyResponse>.Ok(specialty));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [Authorize(Roles = RegistryRoles.Administrator)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await specialtyService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}