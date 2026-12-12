
using Doctors.Api.Data;
using Doctors.Api.DTO;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registry.Contracts.Api;

namespace Doctors.Api.Services;

public class DoctorService(DoctorDbContext db, IClinicClock clock, ILogger<DoctorService> logger) : IDoctorService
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

    // Одинаковые ФИО допускаются: проверки дубликатов нет (решение по ТЗ)
    public async Task<DoctorResponse> CreateAsync(DoctorRequest request, CancellationToken cancellationToken)
    {
        var data = Normalize(request);
        
        await EnsureSpecialtyExistsAsync(data.SpecialtyId, cancellationToken);
        
        var doctor = new Doctor();
        
        Apply(doctor, data);
        db.Add(doctor);
        
        await SaveAsync(cancellationToken);
        
        logger.LogInformation("Создан врач {DoctorId}", doctor.Id);
        
        return await GetByIdAsync(doctor.Id, cancellationToken);
    }

    public async Task<DoctorResponse> UpdateAsync(Guid id, DoctorRequest request, CancellationToken cancellationToken)
    {
        var doctor = await db.Doctors.AsTracking()
                         .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
                     ?? throw new NotFoundException(ErrorCodes.DoctorNotFound, $"Врач с id {id} не найден.");

        var data = Normalize(request);
        
        await EnsureSpecialtyExistsAsync(data.SpecialtyId, cancellationToken);
        
        Apply(doctor, data);

        await SaveAsync(cancellationToken);
        
        logger.LogInformation("Данные врача с id {DoctorId} обновились", doctor.Id);

        return await GetByIdAsync(doctor.Id, cancellationToken);
        
    }

    public async Task<DoctorResponse> UpdateStatusAsync(Guid id, DoctorStatusRequest request, CancellationToken cancellationToken)
    {
        var doctor = await db.Doctors.AsTracking()
                         .FirstOrDefaultAsync(d => d.Id == id, cancellationToken)
                     ?? throw new NotFoundException(ErrorCodes.DoctorNotFound, $"Врач с id {id} не найден.");

        var newStatus = request.Status
                        ?? throw new BadRequestException(ErrorCodes.InvalidRequest, "Статус обязателен.", "status");

        if (doctor.Status == newStatus)
        {
            return await GetByIdAsync(doctor.Id, cancellationToken);
        }

        var now = clock.Now;

        // смена статуса и блокировка слотов: всё или ничего
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        doctor.Status = newStatus;

        if (newStatus == DoctorStatus.Active)
        {
            await db.TimeSlots
                .Where(ts => ts.DoctorId == id && ts.StartsAt > now && ts.Status == SlotStatus.Blocked)
                .ExecuteUpdateAsync(s => s.SetProperty(ts => ts.Status, SlotStatus.Available), cancellationToken);
        }
        else
        {
            await db.TimeSlots
                .Where(ts => ts.DoctorId == id && ts.StartsAt > now && ts.Status == SlotStatus.Available)
                .ExecuteUpdateAsync(s => s.SetProperty(ts => ts.Status, SlotStatus.Blocked), cancellationToken);
        }

        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Статус врача изменён {DoctorId} {Status}", doctor.Id, doctor.Status);

        return await GetByIdAsync(doctor.Id, cancellationToken);
    }

    public async Task<PagedResult<DoctorResponse>> SearchAsync(
        DoctorSearchParams searchParams, CancellationToken cancellationToken)
    {
        var query = db.Doctors.AsNoTracking();

        var lastName = OptionalCollapseSpaces(searchParams.LastName)?.ToLower();
        if (lastName is not null)
        {
            query = query.Where(d => d.LastName.ToLower().Contains(lastName));
        }

        if (searchParams.SpecialtyId is { } specialtyId)
        {
            query = query.Where(d => d.SpecialtyId == specialtyId);
        }

        if (searchParams.Status is { } status)
        {
            query = query.Where(d => d.Status == status);
        }

        var total = await query.CountAsync(cancellationToken);

        var page = query
            .OrderBy(d => d.LastName)
            .ThenBy(d => d.FirstName)
            .ThenBy(d => d.Id)
            .Skip((searchParams.Page - 1) * searchParams.PageSize)
            .Take(searchParams.PageSize);

        var items = await GetDoctorsProjection(page).ToListAsync(cancellationToken);

        return new PagedResult<DoctorResponse>(items, total);
    }

    private async Task EnsureSpecialtyExistsAsync(Guid specialtyId, CancellationToken cancellationToken)
    {
        if (!await db.Specialties.AnyAsync(s => s.Id == specialtyId, cancellationToken))
        {
            throw new NotFoundException(ErrorCodes.SpecialtyNotFound,
                $"Специальность с id {specialtyId} не найдена.");
        }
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
}