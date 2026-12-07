using Doctors.Api.Data;
using Doctors.Api.DTO;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registry.Contracts.Api;

namespace Doctors.Api.Services;

public class DoctorService(DoctorDbContext db, ILogger<DoctorService> logger): IDoctorService
{
    public async Task<DoctorResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var query = db.Doctors.AsNoTracking().Where(d => d.Id == id);
        
        var doctor = await GetDoctorsProjection(query)
                         .FirstOrDefaultAsync(cancellationToken)
                     ?? throw new NotFoundException(ErrorCodes.DoctorNotFound, $"Врач с id {id} не найден.");
        
        return doctor;
    }

    public Task<DoctorResponse> CreateAsync(DoctorRequest request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<DoctorResponse> UpdateAsync(Guid id, DoctorRequest request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<DoctorResponse> UpdateStatusAsync(Guid id, DoctorStatusRequest request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<PagedResult<DoctorResponse>> SearchAsync(DoctorSearchParams searchParams, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
    
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            throw new ConflictException(ErrorCodes.DoctorAlreadyExists, "Доктор уже существует.", "name");
        }
    }
    
    
    private static string CollapseSpaces(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BadRequestException(
                ErrorCodes.InvalidRequest, 
                "Поле 'name' не может быть пустым или состоять только из пробелов.",
                "name"
            );
        }

        // value гарантированно не null после проверки выше, поэтому приведение типа больше не нужно
        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static IQueryable<DoctorResponse> GetDoctorsProjection(IQueryable<Doctor> doctors)
    {
        return doctors.Select( d => new DoctorResponse(
            d.Id,
            d.LastName,
            d.FirstName,
            d.MiddleName,
            d.SpecialtyId,
            d.Specialty.Name,
            d.Cabinet,
            d.Status
            ));
    }

    private static DoctorResponse ToResponse(Doctor d) => new(
        d.Id,
        d.LastName,
        d.FirstName,
        d.MiddleName,
        d.SpecialtyId,
        d.Specialty.Name,
        d.Cabinet,
        d.Status
        );
}