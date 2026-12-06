using Doctors.Api.Data;
using Doctors.Api.DTO;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Npgsql;
using Registry.Contracts.Api;

namespace Doctors.Api.Services;

public class SpecialtyService(DoctorDbContext db, ILogger<SpecialtyService> logger): ISpecialtyService
{
    
    
    public async Task<IReadOnlyList<SpecialtyResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var specialties = await db.Specialties.AsNoTracking()
            .OrderBy(s => s.Name).ToListAsync(cancellationToken);
        
        return specialties.Select(ToResponse).ToList();
    }

    public async Task<SpecialtyResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var specialty = await db.Specialties.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.SpecialtyNotFound, $"Специальность с id {id} не найдена.");
        return ToResponse(specialty);
    }

    public async Task<SpecialtyResponse> CreateAsync(SpecialtyRequest request, CancellationToken cancellationToken)
    {
        var data = CollapseSpaces(request.Name);

        if (await db.Specialties.AnyAsync(s => s.Name.ToLower() == data.ToLower(), cancellationToken))
        {
            throw new ConflictException(ErrorCodes.SpecialtyAlreadyExists, "Специальность уже существует.", "name");
        }

        var specialty = new Specialty();
        
        specialty.Name = data;
        
        db.Specialties.Add(specialty);
        
        await SaveAsync(cancellationToken);
        
        logger.LogInformation("Специальность создана {SpecialtyId}", specialty.Id);

        return ToResponse(specialty);
    }

    public async Task<SpecialtyResponse> UpdateAsync(Guid id, SpecialtyRequest request, CancellationToken cancellationToken)
    {
        var specialty = await db.Specialties.AsTracking()
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
                        ?? throw new NotFoundException(ErrorCodes.SpecialtyNotFound, $"Специальность с id {id} не найдена.");
        var data = CollapseSpaces(request.Name);
        
        if (await db.Specialties.AnyAsync(s => s.Name.ToLower() == data.ToLower() && s.Id != id, cancellationToken))
        {
            throw new ConflictException(ErrorCodes.SpecialtyAlreadyExists, "Специальность уже существует.", "name");
        }
        
        specialty.Name = data;
        
        await SaveAsync(cancellationToken);
        logger.LogInformation("Обновлена специальность {SpecialtyId}", specialty.Id);
        
        return ToResponse(specialty);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var specialty = await db.Specialties.FirstOrDefaultAsync(s => s.Id == id, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.SpecialtyNotFound, $"Специальность с id {id} не найдена.");

        if (await db.Doctors.AnyAsync(d => d.SpecialtyId == specialty.Id, cancellationToken))
        {
            throw new ConflictException(ErrorCodes.SpecialtyInUse,
                "Нельзя удалить специальность, пока есть врачи с этой специальностью.");
        }
        db.Specialties.Remove(specialty);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23503" })
        {
            throw new ConflictException(ErrorCodes.SpecialtyInUse,
                "Нельзя удалить специальность, пока есть врачи с этой специальностью.");
        }
        
        logger.LogInformation("Удалена специальность {SpecialtyId}", specialty.Id);
        
    }
    
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            throw new ConflictException(ErrorCodes.SpecialtyAlreadyExists, "Специальность уже существует.", "name");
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
    
    private static SpecialtyResponse ToResponse(Specialty s) => new(
    s.Id, s.Name);

    

}