using Doctors.Api.Data;
using Doctors.Api.DTO;

namespace Doctors.Api.Services;

public interface ISpecialtyService
{
    Task<IReadOnlyList<SpecialtyResponse>> GetAllAsync(CancellationToken cancellationToken);
    
    Task<SpecialtyResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    
    Task<SpecialtyResponse> CreateAsync(SpecialtyRequest request, CancellationToken cancellationToken);
    
    Task<SpecialtyResponse> UpdateAsync(Guid id, SpecialtyRequest request, CancellationToken cancellationToken);
    
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}