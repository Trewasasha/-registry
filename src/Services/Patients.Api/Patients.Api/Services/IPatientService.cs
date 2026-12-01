using Patients.Api.DTO;

namespace Patients.Api.Services;

public interface IPatientService
{
    Task<PatientResponse> CreatePatientAsync(CreatePatientRequest request, CancellationToken cancellationToken);
    Task<PatientResponse> GetByIdAsync(Guid patientId, CancellationToken cancellationToken);
    Task<PagedResult<PatientResponse>> SearchAsync(SearchPatientRequest request, CancellationToken cancellationToken);
    Task<PatientResponse> UpdatePatientAsync(Guid id, UpdatePatientRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid patientId, CancellationToken cancellationToken);
}
