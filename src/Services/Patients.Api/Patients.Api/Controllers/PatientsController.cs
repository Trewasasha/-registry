using Microsoft.AspNetCore.Mvc;
using Patients.Api.DTO;
using Patients.Api.Services;

namespace Patients.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class PatientsController(IPatientService patientService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreatePatient(CreatePatientRequest request, CancellationToken cancellationToken)
    {
        var patient = await patientService.CreatePatientAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = patient.Id }, ApiResponse<PatientResponse>.Ok(patient));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var patient = await patientService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<PatientResponse>.Ok(patient));
    }

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] SearchPatientRequest request, CancellationToken cancellationToken)
    {
        var patients = await patientService.SearchAsync(request, cancellationToken);
        return Ok(ApiResponse<IEnumerable<PatientResponse>>.Ok(patients));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdatePatient(Guid id, UpdatePatientRequest request, CancellationToken cancellationToken)
    {
        var patient = await patientService.UpdatePatientAsync(id, request, cancellationToken);
        return Ok(ApiResponse<PatientResponse>.Ok(patient));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeletePatient(Guid id, CancellationToken cancellationToken)
    {
        await patientService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}