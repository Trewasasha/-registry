using Doctors.Api.DTO;

namespace Doctors.Api.Services;

public interface IDoctorService
{
   Task<DoctorResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
   
   Task<DoctorResponse> CreateAsync(DoctorRequest request, CancellationToken cancellationToken);
   
   Task<DoctorResponse> UpdateAsync(Guid id, DoctorRequest request, CancellationToken cancellationToken);
   
   Task<DoctorResponse> UpdateStatusAsync(Guid id, DoctorStatusRequest request, CancellationToken cancellationToken);
   
   Task<PagedResult<DoctorResponse>> SearchAsync(DoctorSearchParams searchParams, CancellationToken cancellationToken);
   
}