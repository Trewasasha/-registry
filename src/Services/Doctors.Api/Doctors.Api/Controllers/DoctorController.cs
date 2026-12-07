using Doctors.Api.DTO;
using Doctors.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Registry.Contracts.Api;

namespace Doctors.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/doctors")]
public class DoctorController(IDoctorService doctorService): ControllerBase
{
    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdA(Guid id, CancellationToken cancellationToken)
    {
        var doctor = await doctorService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<DoctorResponse>.Ok(doctor));
    }
    
    
}