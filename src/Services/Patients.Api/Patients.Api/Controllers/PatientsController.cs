using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Patients.Api.DTO;
using Patients.Api.Services;
using Registry.Contracts.Api;
using Registry.Contracts.Security;

namespace Patients.Api.Controllers;

[ApiController]
[Route("api/v1/patients")]
[Authorize]
[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
public class PatientsController(IPatientService patientService) : ControllerBase
{
    /// <summary>Регистрация пациента (администратор, сотрудник регистратуры).</summary>
    [HttpPost]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(typeof(ApiResponse<PatientResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreatePatient(CreatePatientRequest request, CancellationToken cancellationToken)
    {
        var patient = await patientService.CreatePatientAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = patient.Id }, ApiResponse<PatientResponse>.Ok(patient));
    }

    /// <summary>Карточка пациента. Доступна любому авторизованному пользователю (в том числе другим сервисам).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<PatientResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var patient = await patientService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<PatientResponse>.Ok(patient));
    }

    /// <summary>Поиск по ФИО (частичное совпадение), полису ОМС, дате рождения. Общее число — в заголовке X-Total-Count.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PatientResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Search([FromQuery] SearchPatientRequest request, CancellationToken cancellationToken)
    {
        var result = await patientService.SearchAsync(request, cancellationToken);
        Response.Headers["X-Total-Count"] = result.TotalCount.ToString();
        return Ok(ApiResponse<IReadOnlyList<PatientResponse>>.Ok(result.Items));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(typeof(ApiResponse<PatientResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdatePatient(Guid id, UpdatePatientRequest request, CancellationToken cancellationToken)
    {
        var patient = await patientService.UpdatePatientAsync(id, request, cancellationToken);
        return Ok(ApiResponse<PatientResponse>.Ok(patient));
    }

    /// <summary>Мягкое удаление (IsDeleted = true).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = RegistryRoles.AdministratorOrRegistry)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePatient(Guid id, CancellationToken cancellationToken)
    {
        await patientService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
