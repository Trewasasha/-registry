
using Appointment.Api.Clients;
using Appointment.Api.Data;
using Appointment.Api.DTO;
using Appointment.Api.Infrastructure;
using Appointment.Api.Mapping;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registry.Contracts.Api;
using Registry.Contracts.Appointments;

namespace Appointment.Api.Services;

public class AppointmentService(
    AppointmentDbContext dbContext,
    PatientsClient patientsClient,
    DoctorsClient doctorsClient,
    ScheduleClient scheduleClient,
    IClinicClock clock,
    ILogger<AppointmentService> logger) : IAppointmentService
{
    // Активные статусы (совпадают с фильтром уникального индекса: 0, 1).
    private static readonly AppointmentStatus[] ActiveStatuses =
    [
        AppointmentStatus.Pending,
        AppointmentStatus.Confirmed
    ];

    // =====================================================================
    // СОЗДАНИЕ
    // =====================================================================

    public async Task<AppointmentResponse> CreateAsync(
        CreateAppointmentRequest request,
        Guid userId,
        string accessToken,
        CancellationToken cancellationToken)
    {
        if (request.PatientId is null || request.PatientId == Guid.Empty)
        {
            throw new BadRequestException(
                ErrorCodes.PatientNotFound,
                "Не указан пациент.");
        }

        if (request.SlotId is null || request.SlotId == Guid.Empty)
        {
            throw new BadRequestException(
                ErrorCodes.SlotNotFound,
                "Не указан временной слот.");
        }

        if (userId == Guid.Empty)
        {
            throw new BadRequestException(
                ErrorCodes.ServiceUnavailable,
                "Не удалось определить пользователя.");
        }

        var patientId = request.PatientId.Value;
        var slotId = request.SlotId.Value;

        // Пациент должен существовать.
        await patientsClient.GetPatientAsync(
            patientId, accessToken, cancellationToken);

        // Слот должен быть свободен и не в прошлом.
        var slot = await scheduleClient.GetSlotAsync(
            slotId, accessToken, cancellationToken);

        if (slot.Status != SlotStatus.Available)
        {
            throw new ConflictException(
                ErrorCodes.SlotNotAvailable,
                "Выбранный временной слот уже недоступен.");
        }

        if (slot.StartsAt <= clock.Now)
        {
            throw new ConflictException(
                ErrorCodes.SlotNotAvailable,
                "Нельзя записаться на время, которое уже наступило.");
        }

        // Врач должен быть активен.
        var doctor = await doctorsClient.GetDoctorAsync(
            slot.DoctorId, accessToken, cancellationToken);

        if (doctor.Status != DoctorStatus.Active)
        {
            throw new ConflictException(
                ErrorCodes.SlotNotAvailable,
                "Выбранный врач сейчас недоступен для записи.");
        }

        var appointment = new Data.Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            DoctorId = slot.DoctorId,
            SlotId = slot.Id,
            StartsAt = slot.StartsAt,
            Status = AppointmentStatus.Pending,
            CreatedBy = userId
        };

        // Бронируем слот во внешнем сервисе.
        await scheduleClient.BookSlotAsync(
            slot.Id, accessToken, cancellationToken);

        try
        {
            dbContext.Appointments.Add(appointment);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // На слоте уже есть активная запись. Слот НЕ освобождаем:
            // им владеет другая запись, освобождение создало бы двойную запись.
            logger.LogWarning(
                "Для слота {SlotId} уже существует активная запись",
                slot.Id);

            throw new ConflictException(
                ErrorCodes.SlotNotAvailable,
                "На выбранный слот уже существует активная запись.");
        }
        catch (Exception)
        {
            // Запись не сохранилась — компенсация: освобождаем слот.
            if (!await TryReleaseSlotAsync(slot.Id, accessToken))
            {
                throw new ServiceUnavailableException(
                    "Не удалось сохранить запись и освободить временной слот. " +
                    "Требуется проверка состояния бронирования.");
            }

            throw;
        }

        logger.LogInformation(
            "Создана запись {AppointmentId} на слот {SlotId}",
            appointment.Id, appointment.SlotId);

        return appointment.ToResponse();
    }

    // =====================================================================
    // ЧТЕНИЕ
    // =====================================================================

    public async Task<AppointmentResponse> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await dbContext.Appointments
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(AppointmentMappings.Projection)
            .FirstOrDefaultAsync(cancellationToken);

        return result ?? throw AppointmentNotFound(id);
    }

    public Task<PagedResult<AppointmentResponse>> GetAllAsync(
        AppointmentSearchParams search,
        CancellationToken cancellationToken)
        => QueryAsync(search, cancellationToken);

    public Task<PagedResult<AppointmentResponse>> GetByPatientAsync(
        Guid patientId,
        AppointmentSearchParams search,
        CancellationToken cancellationToken)
    {
        search.PatientId = patientId;
        return QueryAsync(search, cancellationToken);
    }

    public Task<PagedResult<AppointmentResponse>> GetByDoctorAsync(
        Guid doctorId,
        AppointmentSearchParams search,
        CancellationToken cancellationToken)
    {
        search.DoctorId = doctorId;
        return QueryAsync(search, cancellationToken);
    }

    private async Task<PagedResult<AppointmentResponse>> QueryAsync(
        AppointmentSearchParams search,
        CancellationToken cancellationToken)
    {
        if (search.DateFrom is { } from && search.DateTo is { } to && from > to)
        {
            throw new BadRequestException(
                AppointmentErrorCodes.ValidationError,
                "Дата начала периода не может быть позже даты окончания.");
        }

        var page = Math.Max(1, search.Page);
        var pageSize = Math.Clamp(search.PageSize, 1, 100);

        var query = dbContext.Appointments.AsNoTracking();

        if (search.DoctorId is { } doctorId)
            query = query.Where(a => a.DoctorId == doctorId);

        if (search.PatientId is { } patientId)
            query = query.Where(a => a.PatientId == patientId);

        if (search.Status is { } status)
            query = query.Where(a => a.Status == status);

        if (search.DateFrom is { } dateFrom)
        {
            var start = dateFrom.ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartsAt >= start);
        }

        if (search.DateTo is { } dateTo)
        {
            // Верхняя граница включает весь последний день.
            var endExclusive = dateTo.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(a => a.StartsAt < endExclusive);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(a => a.StartsAt)
            .ThenBy(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(AppointmentMappings.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResult<AppointmentResponse>(
            items, page, pageSize, totalCount);
    }

    // =====================================================================
    // ПОДТВЕРЖДЕНИЕ
    // =====================================================================

    public async Task<AppointmentResponse> ConfirmAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        var affected = await dbContext.Appointments
            .Where(a => a.Id == id && a.Status == AppointmentStatus.Pending)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(a => a.Status, AppointmentStatus.Confirmed)
                    .SetProperty(a => a.UpdatedAt, now)
                    .SetProperty(a => a.UpdatedBy, userId),
                cancellationToken);

        if (affected == 0)
        {
            var current = await GetStatusAsync(id, cancellationToken);

            // Повторное подтверждение считается успешным (идемпотентность).
            if (current != AppointmentStatus.Confirmed)
            {
                throw InvalidTransition(
                    "Подтвердить можно только запись в статусе «Ожидает».");
            }
        }
        else
        {
            logger.LogInformation("Запись {AppointmentId} подтверждена", id);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    // =====================================================================
    // ОТМЕНА
    // =====================================================================

    public async Task<AppointmentResponse> CancelAsync(
        Guid id,
        CancelRequest request,
        Guid userId,
        string accessToken,
        CancellationToken cancellationToken)
    {
        if (request.CancelledBy is not { } initiator ||
            !Enum.IsDefined(initiator))
        {
            throw new BadRequestException(
                AppointmentErrorCodes.ValidationError,
                "Не указан или некорректен инициатор отмены.");
        }

        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? null
            : request.Reason.Trim();

        var appointment = await dbContext.Appointments
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new { a.Status, a.StartsAt, a.SlotId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw AppointmentNotFound(id);

        if (!ActiveStatuses.Contains(appointment.Status))
        {
            throw InvalidTransition(
                "Отменить можно только запись в статусе «Ожидает» или «Подтверждена».");
        }

        if (appointment.StartsAt <= clock.Now)
        {
            throw InvalidTransition(
                "Отменить можно только будущую запись.");
        }

        // Сначала БД, затем освобождение слота: при сбое освобождения слот
        // останется занятым без активной записи — двойной записи не будет.
        var now = clock.UtcNow;

        var affected = await dbContext.Appointments
            .Where(a => a.Id == id && ActiveStatuses.Contains(a.Status))
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(a => a.Status, AppointmentStatus.Cancelled)
                    .SetProperty(a => a.CancelledBy, (CancelInitiator?)initiator)
                    .SetProperty(a => a.CancellationReason, reason)
                    .SetProperty(a => a.UpdatedAt, now)
                    .SetProperty(a => a.UpdatedBy, userId),
                cancellationToken);

        if (affected == 0)
        {
            throw InvalidTransition(
                "Статус записи изменился. Обновите данные и повторите попытку.");
        }

        logger.LogInformation(
            "Запись {AppointmentId} отменена, инициатор {Initiator}",
            id, initiator);

        // Запись уже отменена — освобождение доводим до конца независимо от отмены запроса.
        if (!await TryReleaseSlotAsync(appointment.SlotId, accessToken))
        {
            throw new ServiceUnavailableException(
                "Запись отменена, но слот расписания освободить не удалось. " +
                "Обратитесь к администратору.");
        }

        return await GetByIdAsync(id, CancellationToken.None);
    }

    // =====================================================================
    // ПЕРЕНОС
    // =====================================================================

    public async Task<AppointmentResponse> RescheduleAsync(
        Guid id,
        RescheduleRequest request,
        Guid userId,
        string accessToken,
        CancellationToken cancellationToken)
    {
        if (request.NewSlotId is null || request.NewSlotId == Guid.Empty)
        {
            throw new BadRequestException(
                ErrorCodes.SlotNotFound,
                "Не указан новый временной слот.");
        }

        var newSlotId = request.NewSlotId.Value;

        var old = await dbContext.Appointments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw AppointmentNotFound(id);

        if (!ActiveStatuses.Contains(old.Status))
        {
            throw InvalidTransition(
                "Перенести можно только запись в статусе «Ожидает» или «Подтверждена».");
        }

        if (old.StartsAt <= clock.Now)
        {
            throw InvalidTransition("Перенести можно только будущую запись.");
        }

        if (newSlotId == old.SlotId)
        {
            throw new BadRequestException(
                AppointmentErrorCodes.ValidationError,
                "Новый слот совпадает с текущим.");
        }

        var newSlot = await scheduleClient.GetSlotAsync(
            newSlotId, accessToken, cancellationToken);

        if (newSlot.Status != SlotStatus.Available ||
            newSlot.StartsAt <= clock.Now)
        {
            throw new ConflictException(
                ErrorCodes.SlotNotAvailable,
                "Выбранный временной слот недоступен.");
        }

        var doctor = await doctorsClient.GetDoctorAsync(
            newSlot.DoctorId, accessToken, cancellationToken);

        if (doctor.Status != DoctorStatus.Active)
        {
            throw new ConflictException(
                ErrorCodes.SlotNotAvailable,
                "Выбранный врач сейчас недоступен для записи.");
        }

        // 1. Бронируем новый слот.
        await scheduleClient.BookSlotAsync(
            newSlot.Id, accessToken, cancellationToken);

        var newAppointment = new Data.Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = old.PatientId,
            DoctorId = newSlot.DoctorId,
            SlotId = newSlot.Id,
            StartsAt = newSlot.StartsAt,
            Status = AppointmentStatus.Pending,
            CreatedBy = userId,
            RescheduledFromId = old.Id
        };

        // 2. Одна локальная транзакция: старая -> Rescheduled, новая -> Pending.
        try
        {
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(cancellationToken);

            var now = clock.UtcNow;

            var affected = await dbContext.Appointments
                .Where(a => a.Id == old.Id && ActiveStatuses.Contains(a.Status))
                .ExecuteUpdateAsync(
                    s => s
                        .SetProperty(a => a.Status, AppointmentStatus.Rescheduled)
                        .SetProperty(a => a.UpdatedAt, now)
                        .SetProperty(a => a.UpdatedBy, userId),
                    cancellationToken);

            if (affected == 0)
            {
                throw InvalidTransition(
                    "Статус записи изменился. Обновите данные и повторите попытку.");
            }

            dbContext.Appointments.Add(newAppointment);
            await dbContext.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Новый слот уже принадлежит другой активной записи — не освобождаем.
            throw new ConflictException(
                ErrorCodes.SlotNotAvailable,
                "На выбранный слот уже существует активная запись.");
        }
        catch (Exception)
        {
            // Компенсация: освобождаем только что забронированный слот.
            if (!await TryReleaseSlotAsync(newSlot.Id, accessToken))
            {
                throw new ServiceUnavailableException(
                    "Не удалось перенести запись и освободить новый слот. " +
                    "Требуется проверка состояния бронирования.");
            }

            throw;
        }

        // 3. Освобождаем старый слот. Запись уже перенесена, поэтому сбой
        //    не откатывает перенос — только логируется (слот «утёк» в Booked).
        if (!await TryReleaseSlotAsync(old.SlotId, accessToken))
        {
            logger.LogError(
                "Перенос {OldId} -> {NewId}: не удалось освободить старый слот {SlotId}",
                old.Id, newAppointment.Id, old.SlotId);
        }

        logger.LogInformation(
            "Запись {OldId} перенесена, новая запись {NewId}",
            old.Id, newAppointment.Id);

        return await GetByIdAsync(newAppointment.Id, CancellationToken.None);
    }

    // =====================================================================
    // ЗАВЕРШЕНИЕ / НЕЯВКА
    // =====================================================================

    public Task<AppointmentResponse> CompleteAsync(
        Guid id,
        Guid userId,
        string accessToken,
        CancellationToken cancellationToken)
        => FinishAsync(
            id, userId, accessToken, AppointmentStatus.Completed, cancellationToken);
    
    public Task<AppointmentResponse> MarkNoShowAsync(
        Guid id,
        Guid userId,
        string accessToken,
        CancellationToken cancellationToken)
        => FinishAsync(
            id, userId, accessToken, AppointmentStatus.NoShow, cancellationToken);

    private async Task<AppointmentResponse> FinishAsync(
        Guid id,
        Guid userId,
        string accessToken,
        AppointmentStatus target,
        CancellationToken cancellationToken)
    {
        var appointment = await dbContext.Appointments
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new { a.Status, a.StartsAt, a.SlotId })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw AppointmentNotFound(id);

        // Повторный вызов с тем же результатом считается успешным —
        // это позволяет безопасно повторять операцию после сбоя.
        if (appointment.Status == target)
            return await GetByIdAsync(id, cancellationToken);

        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            throw InvalidTransition(
                "Завершить приём или отметить неявку можно только для подтверждённой записи.");
        }

        if (appointment.StartsAt > clock.Now)
        {
            throw InvalidTransition(
                "Нельзя изменить статус до начала приёма.");
        }

        // Слот закрываем первым: операция идемпотентна (повторное закрытие — успех).
        // Если БД затем упадёт, ReleaseSlot НЕ вызываем — Closed это исторический
        // статус; клиент просто повторяет запрос.
        await scheduleClient.CloseSlotAsync(
            appointment.SlotId, accessToken, cancellationToken);

        var now = clock.UtcNow;

        var affected = await dbContext.Appointments
            .Where(a => a.Id == id && a.Status == AppointmentStatus.Confirmed)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(a => a.Status, target)
                    .SetProperty(a => a.UpdatedAt, now)
                    .SetProperty(a => a.UpdatedBy, userId),
                cancellationToken);

        if (affected == 0 &&
            await GetStatusAsync(id, cancellationToken) != target)
        {
            throw InvalidTransition(
                "Статус записи изменился. Обновите данные и повторите попытку.");
        }

        logger.LogInformation(
            "Запись {AppointmentId} переведена в статус {Status}", id, target);

        return await GetByIdAsync(id, cancellationToken);
    }

    // =====================================================================
    // ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ
    // =====================================================================

    private async Task<AppointmentStatus> GetStatusAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var status = await dbContext.Appointments
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => (AppointmentStatus?)a.Status)
            .FirstOrDefaultAsync(cancellationToken);

        return status ?? throw AppointmentNotFound(id);
    }

    /// <summary>Освобождение слота без проброса ошибок. Возвращает true при успехе.</summary>
    private async Task<bool> TryReleaseSlotAsync(Guid slotId, string accessToken)
    {
        try
        {
            await scheduleClient.ReleaseSlotAsync(
                slotId, accessToken, CancellationToken.None);

            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex, "Не удалось освободить слот {SlotId}", slotId);

            return false;
        }
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static NotFoundException AppointmentNotFound(Guid id) =>
        new(AppointmentErrorCodes.AppointmentNotFound,
            "Запись на приём не найдена.");

    private static ConflictException InvalidTransition(string message) =>
        new(AppointmentErrorCodes.InvalidStatusTransition, message);
}
