using Microsoft.EntityFrameworkCore;
using Patients.Api.Data;
using Patients.Api.DTO;
using Patients.Api.Exceptions;

namespace Patients.Api.Services;

public class PatientService(PatientsDbContext db) : IPatientService
{
    // Все чтения и изменения работают только с неудалёнными пациентами
    private IQueryable<Patient> ActivePatients => db.Patients.Where(p => !p.IsDeleted);

    public async Task<PatientResponse> CreatePatientAsync(CreatePatientRequest request, CancellationToken cancellationToken)
    {
        if (await ExistsDuplicateAsync(request.FirstName, request.LastName, request.MiddleName,
                request.BirthDate, request.PoliceNumber, null, cancellationToken))
        {
            throw new ConflictException(ErrorCodes.PatientAlreadyExists,
                "Пациент с такими данными уже зарегистрирован.");
        }

        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            MiddleName = request.MiddleName,
            BirthDate = request.BirthDate,
            PoliceNumber = request.PoliceNumber,
            PhoneNumber = request.PhoneNumber
        };

        db.Patients.Add(patient);
        await db.SaveChangesAsync(cancellationToken);

        return ToResponse(patient);
    }

    public async Task<PatientResponse> GetByIdAsync(Guid patientId, CancellationToken cancellationToken)
    {
        var patient = await ActivePatients
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.PatientNotFound, $"Пациент с id {patientId} не найден.");

        return ToResponse(patient);
    }

    public async Task<IEnumerable<PatientResponse>> SearchAsync(SearchPatientRequest request, CancellationToken cancellationToken)
    {
        var hasName = !string.IsNullOrWhiteSpace(request.SearchString);
        var hasPolicy = !string.IsNullOrWhiteSpace(request.PoliceNumber);

        if (!hasName && !hasPolicy && request.BirthDate is null)
        {
            throw new BadRequestException(ErrorCodes.InvalidRequest, "Укажите хотя бы один критерий поиска.");
        }

        var query = ActivePatients.AsNoTracking();

        if (hasName)
        {
            // Каждое слово («Иванов Иван») должно частично совпасть с фамилией, именем или отчеством
            var tokens = request.SearchString!.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var token in tokens)
            {
                var pattern = $"%{token}%";
                query = query.Where(p =>
                    EF.Functions.ILike(p.LastName, pattern) ||
                    EF.Functions.ILike(p.FirstName, pattern) ||
                    (p.MiddleName != null && EF.Functions.ILike(p.MiddleName, pattern)));
            }
        }

        if (hasPolicy)
        {
            var policy = request.PoliceNumber!.Trim();
            query = query.Where(p => p.PoliceNumber == policy);
        }

        if (request.BirthDate is not null)
        {
            var birthDate = request.BirthDate.Value;
            query = query.Where(p => p.BirthDate == birthDate);
        }

        var patients = await query
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
            .ToListAsync(cancellationToken);

        return patients.Select(ToResponse).ToList();
    }

    public async Task<PatientResponse> UpdatePatientAsync(Guid id, UpdatePatientRequest request, CancellationToken cancellationToken)
    {
        var patient = await ActivePatients.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.PatientNotFound, $"Пациент с id {id} не найден.");

        if (await ExistsDuplicateAsync(request.FirstName, request.LastName, request.MiddleName,
                request.BirthDate, request.PoliceNumber, id, cancellationToken))
        {
            throw new ConflictException(ErrorCodes.PatientAlreadyExists,
                "Другой пациент с такими данными уже зарегистрирован.");
        }

        patient.FirstName = request.FirstName;
        patient.LastName = request.LastName;
        patient.MiddleName = request.MiddleName;
        patient.BirthDate = request.BirthDate;
        patient.PoliceNumber = request.PoliceNumber;
        patient.PhoneNumber = request.PhoneNumber;

        await db.SaveChangesAsync(cancellationToken);
        return ToResponse(patient);
    }

    public async Task DeleteAsync(Guid patientId, CancellationToken cancellationToken)
    {
        var patient = await db.Patients.FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            ?? throw new NotFoundException(ErrorCodes.PatientNotFound, $"Пациент с id {patientId} не найден.");

        if (patient.IsDeleted)
        {
            return; // повторное удаление идемпотентно
        }

        patient.IsDeleted = true; // soft delete
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> ExistsDuplicateAsync(
        string firstName,
        string lastName,
        string? middleName,
        DateOnly birthDate,
        string? policeNumber,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var query = ActivePatients;

        if (excludeId is not null)
        {
            query = query.Where(p => p.Id != excludeId);
        }

        // Полис указан — уникальность строго по нему
        if (!string.IsNullOrWhiteSpace(policeNumber))
        {
            return await query.AnyAsync(p => p.PoliceNumber == policeNumber, cancellationToken);
        }

        // Полиса нет — ФИО + дата рождения
        return await query.AnyAsync(p =>
            p.FirstName == firstName &&
            p.LastName == lastName &&
            p.MiddleName == middleName &&
            p.BirthDate == birthDate, cancellationToken);
    }

    private static PatientResponse ToResponse(Patient p) => new(
        p.Id, p.FirstName, p.LastName, p.MiddleName, p.BirthDate, p.PoliceNumber, p.PhoneNumber);
}