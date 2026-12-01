using Microsoft.EntityFrameworkCore;
using Npgsql;
using Patients.Api.Data;
using Patients.Api.DTO;
using Registry.Contracts.Api;

namespace Patients.Api.Services;

public sealed class PatientService(PatientsDbContext db, ILogger<PatientService> logger) : IPatientService
{
    private const int MaxSearchTokens = 5;

    private sealed record PatientData(
        string LastName,
        string FirstName,
        string? MiddleName,
        DateOnly BirthDate,
        string? Phone,
        string? PolicyNumber);

    // Все чтения и изменения работают только с неудалёнными пациентами.
    private IQueryable<Patient> ActivePatients => db.Patients.Where(p => !p.IsDeleted);

    public async Task<PatientResponse> CreatePatientAsync(CreatePatientRequest request, CancellationToken cancellationToken)
    {
        var data = Normalize(request);
        await EnsureNoDuplicateAsync(data, null, cancellationToken);

        var patient = new Patient();
        Apply(patient, data);
        db.Patients.Add(patient);

        await SaveAsync(cancellationToken);

        // В журнал пишется только идентификатор: ФИО, полис и телефон — персональные данные.
        logger.LogInformation("Зарегистрирован пациент {PatientId}", patient.Id);
        return ToResponse(patient);
    }

    public async Task<PatientResponse> GetByIdAsync(Guid patientId, CancellationToken cancellationToken)
    {
        var patient = await ActivePatients.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            ?? throw PatientNotFound(patientId);

        return ToResponse(patient);
    }

    public async Task<PagedResult<PatientResponse>> SearchAsync(SearchPatientRequest request, CancellationToken cancellationToken)
    {
        var tokens = (request.SearchString ?? string.Empty)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Take(MaxSearchTokens)
            .ToList();
        var policy = string.IsNullOrWhiteSpace(request.PolicyNumber) ? null : request.PolicyNumber.Trim();

        if (tokens.Count == 0 && policy is null && request.BirthDate is null)
        {
            throw new BadRequestException(ErrorCodes.InvalidRequest, "Укажите хотя бы один критерий поиска.");
        }

        var query = ActivePatients.AsNoTracking();

        // Каждое слово («Иванов Иван») должно частично совпасть с фамилией, именем или отчеством.
        foreach (var token in tokens)
        {
            var pattern = $"%{EscapeLike(token)}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.LastName, pattern, "\\") ||
                EF.Functions.ILike(p.FirstName, pattern, "\\") ||
                (p.MiddleName != null && EF.Functions.ILike(p.MiddleName, pattern, "\\")));
        }

        if (policy is not null)
        {
            query = query.Where(p => p.PolicyNumber == policy);
        }

        if (request.BirthDate is { } birthDate)
        {
            query = query.Where(p => p.BirthDate == birthDate);
        }

        var total = await query.CountAsync(cancellationToken);
        var patients = await query
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ThenBy(p => p.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<PatientResponse>(patients.Select(ToResponse).ToList(), total);
    }

    public async Task<PatientResponse> UpdatePatientAsync(Guid id, UpdatePatientRequest request, CancellationToken cancellationToken)
    {
        var patient = await ActivePatients.FirstOrDefaultAsync(p => p.Id == id, cancellationToken)
            ?? throw PatientNotFound(id);

        var data = Normalize(request);
        await EnsureNoDuplicateAsync(data, id, cancellationToken);

        Apply(patient, data);
        await SaveAsync(cancellationToken);

        logger.LogInformation("Обновлена карточка пациента {PatientId}", id);
        return ToResponse(patient);
    }

    public async Task DeleteAsync(Guid patientId, CancellationToken cancellationToken)
    {
        var patient = await db.Patients.FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            ?? throw PatientNotFound(patientId);

        if (patient.IsDeleted)
        {
            return; // повторное удаление идемпотентно
        }

        patient.IsDeleted = true; // soft delete (ТЗ, п. 4.1.1.1)
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Пациент {PatientId} помечен как удалённый", patientId);
    }

    private async Task EnsureNoDuplicateAsync(PatientData data, Guid? excludeId, CancellationToken cancellationToken)
    {
        var query = ActivePatients;

        if (excludeId is { } id)
        {
            query = query.Where(p => p.Id != id);
        }

        // Полис указан — уникальность строго по нему.
        if (data.PolicyNumber is { } policy)
        {
            if (await query.AnyAsync(p => p.PolicyNumber == policy, cancellationToken))
            {
                throw new ConflictException(ErrorCodes.PatientAlreadyExists,
                    "Пациент с таким номером полиса ОМС уже зарегистрирован.", "policyNumber");
            }

            return;
        }

        // Полиса нет — ФИО + дата рождения.
        var (last, first, middle, birth) = (data.LastName, data.FirstName, data.MiddleName, data.BirthDate);
        if (await query.AnyAsync(p =>
                p.LastName == last && p.FirstName == first && p.MiddleName == middle && p.BirthDate == birth,
                cancellationToken))
        {
            throw new ConflictException(ErrorCodes.PatientAlreadyExists,
                "Пациент с такими ФИО и датой рождения уже зарегистрирован.");
        }
    }

    /// <summary>Сохраняет изменения; гонку между проверкой дубликата и вставкой превращает в 409, а не в 500.</summary>
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            throw new ConflictException(ErrorCodes.PatientAlreadyExists, "Пациент с такими данными уже зарегистрирован.");
        }
    }

    private static PatientData Normalize(PatientRequestBase request) => new(
        LastName: CollapseSpaces(request.LastName)!,
        FirstName: CollapseSpaces(request.FirstName)!,
        MiddleName: CollapseSpaces(request.MiddleName),
        BirthDate: request.BirthDate
            ?? throw new BadRequestException(ErrorCodes.InvalidRequest, "Дата рождения обязательна.", "birthDate"),
        Phone: CollapseSpaces(request.Phone),
        PolicyNumber: CollapseSpaces(request.PolicyNumber));

    private static void Apply(Patient patient, PatientData data)
    {
        patient.LastName = data.LastName;
        patient.FirstName = data.FirstName;
        patient.MiddleName = data.MiddleName;
        patient.BirthDate = data.BirthDate;
        patient.Phone = data.Phone;
        patient.PolicyNumber = data.PolicyNumber;
    }

    /// <summary>Обрезает пробелы по краям, схлопывает повторные пробелы, пустую строку превращает в null.</summary>
    private static string? CollapseSpaces(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static NotFoundException PatientNotFound(Guid id) =>
        new(ErrorCodes.PatientNotFound, $"Пациент с id {id} не найден.");

    private static PatientResponse ToResponse(Patient p) => new(
        p.Id, p.LastName, p.FirstName, p.MiddleName, p.BirthDate, p.Phone, p.PolicyNumber);
}
