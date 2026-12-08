using Doctors.Api.Data;
using Doctors.Api.DTO;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registry.Contracts.Api;

namespace Doctors.Api.Services;

public class DoctorService(DoctorDbContext db, ILogger<DoctorService> logger): IDoctorService
{

    private sealed record DoctorData(
        string LastName,
        string FirstName,
        string? MiddleName,
        Guid SpecialtyId,
        string? Cabinet
        );
    
    
    public async Task<DoctorResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var query = db.Doctors.AsNoTracking().Where(d => d.Id == id);
        
        var doctor = await GetDoctorsProjection(query)
                         .FirstOrDefaultAsync(cancellationToken)
                     ?? throw new NotFoundException(ErrorCodes.DoctorNotFound, $"Врач с id {id} не найден.");
        
        return doctor;
    }

    // Нет проверки на создание дубликатов
    public async Task<DoctorResponse> CreateAsync(DoctorRequest request, CancellationToken cancellationToken)
    {
        var data = Normalize(request);
        
        if ( !await db.Specialties.AnyAsync(s => s.Id == data.SpecialtyId, cancellationToken))
        {
            throw new NotFoundException(ErrorCodes.SpecialtyNotFound,
                $"Специальность с id {data.SpecialtyId} не найдена.");
        }

        if (await db.Doctors.AnyAsync(d =>
                    d.FirstName == data.FirstName && 
                    d.LastName == data.LastName && 
                    d.MiddleName == data.MiddleName,
                    cancellationToken
                ))
        {
            throw new ConflictException(ErrorCodes.DoctorAlreadyExists, "Врач с такими данными уже создан");
        }
        var doctor = new Doctor();
        
        Apply(doctor, data);
        db.Add(doctor);
        
        await SaveAsync(cancellationToken);
        
        logger.LogInformation("Создан врач {DoctorId}", doctor.Id);
        
        return await GetByIdAsync(doctor.Id, cancellationToken);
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
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23503" })
        {
            throw new NotFoundException(ErrorCodes.SpecialtyNotFound, "Специальность не найдена.");
        }
    }

    private static DoctorData Normalize(DoctorRequest request) => new(
        LastName: RequiredCollapseSpaces(request.LastName, "lastName"),
        FirstName: RequiredCollapseSpaces(request.FirstName, "firstName"),
        MiddleName: OptionalCollapseSpaces(request.MiddleName),
        SpecialtyId: request.SpecialtyId 
                     ?? throw new BadRequestException(ErrorCodes.InvalidRequest, "Специальность обязательна.", "specialtyId"),
        Cabinet: OptionalCollapseSpaces(request.Cabinet)
        );
    
    // общая часть: только нормализация непустой строки
    private static string Collapse(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    
    // обязательная: пусто -> ошибка, иначе Collapse(value)
    private static string RequiredCollapseSpaces(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BadRequestException(
                ErrorCodes.InvalidRequest, 
                $"Поле {name} не может быть пустым или состоять только из пробелов.",
                name
            );
        }
        return Collapse(value);
    }
    
    // необязательная: пусто -> null
    private static string? OptionalCollapseSpaces(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : Collapse(value);

    private static void Apply(Doctor doctor, DoctorData data)
    {
        doctor.LastName = data.LastName;
        doctor.FirstName = data.FirstName;
        doctor.MiddleName = data.MiddleName;
        doctor.SpecialtyId = data.SpecialtyId;
        doctor.Cabinet = data.Cabinet;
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