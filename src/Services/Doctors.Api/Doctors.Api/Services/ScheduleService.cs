
using Doctors.Api.Data;
using Doctors.Api.DTO;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Registry.Contracts.Api;

namespace Doctors.Api.Services;

public class ScheduleService(DoctorDbContext db, IClinicClock clock, ILogger<ScheduleService> logger)
    : IScheduleService
{
    // длительность слота ограничена в DTO значением 480
    private const int MaxSlotMinutes = 480;
    private const int MaxGenerationDays = 93;

    private sealed record SlotInfo(DateTime StartsAt, int DurationMinutes);

    // ---------------------------------------------------------------------
    // Создание
    // ---------------------------------------------------------------------

    public async Task<int> GenerateScheduleAsync(ScheduleGenerationRequest request, CancellationToken cancellationToken)
    {
        var doctor = await GetDoctorForScheduleAsync(request.DoctorId, cancellationToken);

        var days = request.DateTo.DayNumber - request.DateFrom.DayNumber + 1;
        if (days > MaxGenerationDays)
        {
            throw new BadRequestException(ErrorCodes.InvalidRequest,
                $"Период формирования расписания не должен превышать {MaxGenerationDays} дней.", "dateTo");
        }

        var now = clock.Now;
        var slotStatus = SlotStatusFor(doctor.Status);
        var workDays = request.DaysOfWeek.ToHashSet();
        var duration = TimeSpan.FromMinutes(request.DurationMinutes);

        // слот предыдущего дня может заходить в первый день периода, поэтому окно шире
        var windowStart = request.DateFrom.ToDateTime(TimeOnly.MinValue).AddMinutes(-MaxSlotMinutes);
        var windowEnd = request.DateTo.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var existing = await db.TimeSlots
            .AsNoTracking()
            .Where(ts => ts.DoctorId == request.DoctorId
                         && ts.StartsAt >= windowStart
                         && ts.StartsAt < windowEnd)
            .Select(ts => new SlotInfo(ts.StartsAt, ts.DurationMinutes))
            .ToListAsync(cancellationToken);

        var newSlots = new List<TimeSlot>();

        for (var date = request.DateFrom; date <= request.DateTo; date = date.AddDays(1))
        {
            if (!workDays.Contains(date.DayOfWeek)) continue;

            var dayEnd = date.ToDateTime(request.EndTime);

            // слоты идут с шагом, равным длительности, поэтому между собой не пересекаются:
            // сравниваем только с уже существующими
            for (var start = date.ToDateTime(request.StartTime); start + duration <= dayEnd; start += duration)
            {
                if (start <= now) continue; // прошедшие слоты не создаём

                var end = start + duration;
                var overlaps = existing.Any(s => start < s.StartsAt.AddMinutes(s.DurationMinutes) && s.StartsAt < end);
                if (overlaps) continue;

                newSlots.Add(new TimeSlot
                {
                    DoctorId = request.DoctorId,
                    StartsAt = start,
                    DurationMinutes = request.DurationMinutes,
                    Status = slotStatus
                });
            }
        }

        if (newSlots.Count > 0)
        {
            db.TimeSlots.AddRange(newSlots);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex) when (IsUniqueViolation(ex))
            {
                throw new ConflictException(ErrorCodes.SlotOverlap,
                    "Слоты пересекаются с уже существующими. Возможно, расписание формируется параллельно.");
            }
        }

        logger.LogInformation("Сгенерировано {Count} слотов для врача {DoctorId}", newSlots.Count, request.DoctorId);
        return newSlots.Count;
    }

    public async Task<TimeSlotResponse> AddSlotAsync(TimeSlotRequest request, CancellationToken cancellationToken)
    {
        var doctor = await GetDoctorForScheduleAsync(request.DoctorId, cancellationToken);

        var start = ValidateStart(request.StartsAt);
        await EnsureNoOverlapAsync(request.DoctorId, start, request.DurationMinutes, Guid.Empty, cancellationToken);

        var slot = new TimeSlot
        {
            DoctorId = request.DoctorId,
            StartsAt = start,
            DurationMinutes = request.DurationMinutes,
            Status = SlotStatusFor(doctor.Status)
        };

        db.TimeSlots.Add(slot);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (IsUniqueViolation(ex))
        {
            throw new ConflictException(ErrorCodes.SlotOverlap,
                "Слот с таким временем начала для этого врача уже существует.", "startsAt");
        }

        logger.LogInformation("Создан слот {SlotId} для врача {DoctorId}", slot.Id, slot.DoctorId);

        return ToResponse(slot);
    }

    // ---------------------------------------------------------------------
    // Чтение
    // ---------------------------------------------------------------------

    public async Task<IReadOnlyList<TimeSlotResponse>> GetAvailableSlotsAsync(
        AvailableSlotsRequest request, CancellationToken cancellationToken)
    {
        await EnsureDoctorExistsAsync(request.DoctorId, cancellationToken);

        var (dayStart, dayEnd) = DayBounds(request.Date);
        var now = clock.Now;

        return await db.TimeSlots
            .AsNoTracking()
            .Where(ts => ts.DoctorId == request.DoctorId
                         && ts.StartsAt >= dayStart
                         && ts.StartsAt < dayEnd
                         && ts.StartsAt > now
                         && ts.Status == SlotStatus.Available)
            .OrderBy(ts => ts.StartsAt)
            .Select(ts => new TimeSlotResponse(ts.Id, ts.DoctorId, ts.StartsAt, ts.DurationMinutes, ts.Status))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TimeSlotResponse>> GetSlotsByDateAsync(
        AvailableSlotsRequest request, CancellationToken cancellationToken)
    {
        await EnsureDoctorExistsAsync(request.DoctorId, cancellationToken);

        var (dayStart, dayEnd) = DayBounds(request.Date);

        return await db.TimeSlots
            .AsNoTracking()
            .Where(ts => ts.DoctorId == request.DoctorId
                         && ts.StartsAt >= dayStart
                         && ts.StartsAt < dayEnd)
            .OrderBy(ts => ts.StartsAt)
            .Select(ts => new TimeSlotResponse(ts.Id, ts.DoctorId, ts.StartsAt, ts.DurationMinutes, ts.Status))
            .ToListAsync(cancellationToken);
    }

    public Task<TimeSlotResponse> GetSlotByIdAsync(Guid slotId, CancellationToken cancellationToken) =>
        GetSlotAsync(slotId, cancellationToken);

    // ---------------------------------------------------------------------
    // Шаг 8: ручная корректировка
    // Менять и удалять можно только свободные и заблокированные слоты.
    // Занятый слот сначала освобождают (release), закрытый уже история.
    // ---------------------------------------------------------------------

    public async Task<TimeSlotResponse> UpdateSlotAsync(
        Guid slotId, SlotUpdateRequest request, CancellationToken cancellationToken)
    {
        var slot = await db.TimeSlots.AsNoTracking()
                       .FirstOrDefaultAsync(ts => ts.Id == slotId, cancellationToken)
                   ?? throw SlotNotFound(slotId);

        EnsureEditable(slot.Status, "изменить");

        var start = ValidateStart(request.StartsAt!.Value);
        var duration = request.DurationMinutes!.Value;

        await EnsureNoOverlapAsync(slot.DoctorId, start, duration, slotId, cancellationToken);

        int affected;
        try
        {
            // условие по статусу в самом UPDATE: если слот успели занять, строка не изменится
            affected = await db.TimeSlots
                .Where(ts => ts.Id == slotId
                             && (ts.Status == SlotStatus.Available || ts.Status == SlotStatus.Blocked))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(ts => ts.StartsAt, start)
                    .SetProperty(ts => ts.DurationMinutes, duration), cancellationToken);
        }
        catch (Exception ex) when (IsUniqueViolation(ex))
        {
            throw new ConflictException(ErrorCodes.SlotOverlap,
                "Слот с таким временем начала для этого врача уже существует.", "startsAt");
        }

        if (affected == 0)
        {
            throw new ConflictException(ErrorCodes.SlotNotAvailable,
                "Слот уже изменился (возможно, его заняли), повторите запрос.");
        }

        logger.LogInformation("Слот {SlotId} изменён", slotId);
        return await GetSlotAsync(slotId, cancellationToken);
    }

    public async Task<TimeSlotResponse> BlockSlotAsync(Guid slotId, CancellationToken cancellationToken)
    {
        var affected = await db.TimeSlots
            .Where(ts => ts.Id == slotId && ts.Status == SlotStatus.Available)
            .ExecuteUpdateAsync(s => s.SetProperty(ts => ts.Status, SlotStatus.Blocked), cancellationToken);

        var slot = await GetSlotAsync(slotId, cancellationToken);

        if (affected > 0)
        {
            logger.LogInformation("Слот {SlotId} заблокирован вручную", slotId);
            return slot;
        }

        // повторная блокировка не ошибка
        if (slot.Status == SlotStatus.Blocked) return slot;

        throw new ConflictException(ErrorCodes.SlotNotAvailable,
            "Заблокировать можно только свободный слот. Занятый сначала освободите.");
    }

    public async Task<TimeSlotResponse> UnblockSlotAsync(Guid slotId, CancellationToken cancellationToken)
    {
        var info = await db.TimeSlots.AsNoTracking()
                       .Where(ts => ts.Id == slotId)
                       .Select(ts => new { ts.Status, ts.StartsAt, DoctorStatus = ts.Doctor.Status })
                       .FirstOrDefaultAsync(cancellationToken)
                   ?? throw SlotNotFound(slotId);

        // повторная разблокировка не ошибка
        if (info.Status == SlotStatus.Available) return await GetSlotAsync(slotId, cancellationToken);

        if (info.Status != SlotStatus.Blocked)
        {
            throw new ConflictException(ErrorCodes.SlotNotAvailable, "Разблокировать можно только заблокированный слот.");
        }

        if (info.StartsAt <= clock.Now)
        {
            throw new ConflictException(ErrorCodes.SlotInPast, "Нельзя разблокировать слот, который уже начался.");
        }

        if (info.DoctorStatus != DoctorStatus.Active)
        {
            throw new ConflictException(ErrorCodes.SlotNotAvailable,
                "Врач сейчас не работает: слоты откроются при возврате врача в статус Active.");
        }

        var affected = await db.TimeSlots
            .Where(ts => ts.Id == slotId && ts.Status == SlotStatus.Blocked)
            .ExecuteUpdateAsync(s => s.SetProperty(ts => ts.Status, SlotStatus.Available), cancellationToken);

        if (affected > 0) logger.LogInformation("Слот {SlotId} разблокирован вручную", slotId);

        return await GetSlotAsync(slotId, cancellationToken);
    }

    public async Task DeleteSlotAsync(Guid slotId, CancellationToken cancellationToken)
    {
        var affected = await db.TimeSlots
            .Where(ts => ts.Id == slotId
                         && (ts.Status == SlotStatus.Available || ts.Status == SlotStatus.Blocked))
            .ExecuteDeleteAsync(cancellationToken);

        if (affected > 0)
        {
            logger.LogInformation("Слот {SlotId} удалён", slotId);
            return;
        }

        var status = await db.TimeSlots.AsNoTracking()
            .Where(ts => ts.Id == slotId)
            .Select(ts => (SlotStatus?)ts.Status)
            .FirstOrDefaultAsync(cancellationToken);

        if (status is null) throw SlotNotFound(slotId);

        EnsureEditable(status.Value, "удалить");
    }

    // ---------------------------------------------------------------------
    // Для Appointment Service
    // ---------------------------------------------------------------------

    public async Task<TimeSlotResponse> BookSlotAsync(Guid slotId, CancellationToken cancellationToken)
    {
        var now = clock.Now;

        // один атомарный UPDATE: гонку двух запросов выигрывает только один
        var affected = await db.TimeSlots
            .Where(ts => ts.Id == slotId && ts.Status == SlotStatus.Available && ts.StartsAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(ts => ts.Status, SlotStatus.Booked), cancellationToken);

        if (affected == 0)
        {
            var current = await db.TimeSlots.AsNoTracking()
                .Where(ts => ts.Id == slotId)
                .Select(ts => new { ts.Status, ts.StartsAt })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw SlotNotFound(slotId);

            if (current.Status == SlotStatus.Closed || current.StartsAt <= now)
            {
                throw new ConflictException(ErrorCodes.SlotInPast, "Нельзя занять слот, который уже начался.");
            }

            throw new ConflictException(ErrorCodes.SlotNotAvailable, "Слот недоступен для записи.");
        }

        logger.LogInformation("Слот {SlotId} занят", slotId);
        return await GetSlotAsync(slotId, cancellationToken);
    }

    public async Task<TimeSlotResponse> ReleaseSlotAsync(Guid slotId, CancellationToken cancellationToken)
    {
        var info = await db.TimeSlots.AsNoTracking()
            .Where(ts => ts.Id == slotId)
            .Select(ts => new { ts.Status, ts.StartsAt, DoctorStatus = ts.Doctor.Status })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw SlotNotFound(slotId);

        if (info.Status == SlotStatus.Booked)
        {
            // освободить слот можно по-разному: прошедший закрываем, у врача в отпуске блокируем
            var target = info.StartsAt <= clock.Now ? SlotStatus.Closed
                : info.DoctorStatus != DoctorStatus.Active ? SlotStatus.Blocked
                : SlotStatus.Available;

            var affected = await db.TimeSlots
                .Where(ts => ts.Id == slotId && ts.Status == SlotStatus.Booked)
                .ExecuteUpdateAsync(s => s.SetProperty(ts => ts.Status, target), cancellationToken);

            if (affected > 0)
            {
                logger.LogInformation("Слот {SlotId} освобождён, новый статус {Status}", slotId, target);
            }
        }
        else
        {
            // идемпотентность: повторный вызов не ошибка
            logger.LogInformation("Слот {SlotId} не в статусе Booked, освобождение не требуется", slotId);
        }

        return await GetSlotAsync(slotId, cancellationToken);
    }

    // ---------------------------------------------------------------------
    // Шаг 11: закрытие прошедших слотов
    // Занятые (Booked) не трогаем: приём состоялся или будет отмечен Appointment Service.
    // ---------------------------------------------------------------------

    public async Task<int> ClosePastSlotsAsync(CancellationToken cancellationToken)
    {
        var now = clock.Now;

        var closed = await db.TimeSlots
            .Where(ts => ts.StartsAt <= now
                         && (ts.Status == SlotStatus.Available || ts.Status == SlotStatus.Blocked))
            .ExecuteUpdateAsync(s => s.SetProperty(ts => ts.Status, SlotStatus.Closed), cancellationToken);

        if (closed > 0)
        {
            logger.LogInformation("Закрыто прошедших слотов: {Count}", closed);
        }

        return closed;
    }

    public async Task<TimeSlotResponse> CloseSlotAsync(
        Guid slotId,
        CancellationToken cancellationToken)
    {
        // Атомарно закрываем только занятый слот.
        var affected = await db.TimeSlots
            .Where(ts => ts.Id == slotId && ts.Status == SlotStatus.Booked)
            .ExecuteUpdateAsync(
                s => s.SetProperty(ts => ts.Status, SlotStatus.Closed),
                cancellationToken);

        if (affected > 0)
        {
            logger.LogInformation(
                "Занятый слот {SlotId} закрыт",
                slotId);

            return await GetSlotAsync(slotId, cancellationToken);
        }

        // Если UPDATE ничего не изменил, выясняем причину.
        var currentStatus = await db.TimeSlots
            .AsNoTracking()
            .Where(ts => ts.Id == slotId)
            .Select(ts => (SlotStatus?)ts.Status)
            .FirstOrDefaultAsync(cancellationToken);

        if (currentStatus is null)
        {
            throw SlotNotFound(slotId);
        }

        // Повторное закрытие считаем успешным (идемпотентность).
        if (currentStatus == SlotStatus.Closed)
        {
            return await GetSlotAsync(slotId, cancellationToken);
        }

        throw new ConflictException(
            ErrorCodes.SlotNotAvailable,
            "Закрыть можно только занятый слот.");
    }

    // ---------------------------------------------------------------------
    // Вспомогательные методы
    // ---------------------------------------------------------------------

    // слоты можно создавать у действующего врача и у врача в отпуске (они будут Blocked); уволенному нельзя
    private async Task<Doctor> GetDoctorForScheduleAsync(Guid doctorId, CancellationToken cancellationToken)
    {
        var doctor = await db.Doctors.AsNoTracking()
                         .FirstOrDefaultAsync(d => d.Id == doctorId, cancellationToken)
                     ?? throw new NotFoundException(ErrorCodes.DoctorNotFound, $"Врач с id {doctorId} не найден.");

        if (doctor.Status == DoctorStatus.Dismissed)
        {
            throw new ConflictException(ErrorCodes.InvalidRequest, "Нельзя формировать расписание уволенному врачу.");
        }

        return doctor;
    }

    private async Task EnsureDoctorExistsAsync(Guid doctorId, CancellationToken cancellationToken)
    {
        if (!await db.Doctors.AnyAsync(d => d.Id == doctorId, cancellationToken))
        {
            throw new NotFoundException(ErrorCodes.DoctorNotFound, $"Врач с id {doctorId} не найден.");
        }
    }

    // колонка timestamp без часового пояса: принимаем только местное время без смещения и не в прошлом
    private DateTime ValidateStart(DateTime startsAt)
    {
        if (startsAt.Kind != DateTimeKind.Unspecified)
        {
            throw new BadRequestException(ErrorCodes.InvalidRequest,
                "Укажите местное время без часового пояса, например 2026-12-14T09:00:00.", "startsAt");
        }

        if (startsAt <= clock.Now)
        {
            throw new BadRequestException(ErrorCodes.SlotInPast, "Слот не может начинаться в прошлом.", "startsAt");
        }

        return startsAt;
    }

    // excludeSlotId: слот, который сам себе не мешает (при изменении); Guid.Empty, если исключать нечего
    private async Task EnsureNoOverlapAsync(
        Guid doctorId, DateTime start, int durationMinutes, Guid excludeSlotId, CancellationToken cancellationToken)
    {
        var end = start.AddMinutes(durationMinutes);

        // кандидаты на пересечение начинаются не раньше чем за MaxSlotMinutes до нового слота
        var candidates = await db.TimeSlots
            .AsNoTracking()
            .Where(ts => ts.DoctorId == doctorId
                         && ts.Id != excludeSlotId
                         && ts.StartsAt < end
                         && ts.StartsAt > start.AddMinutes(-MaxSlotMinutes))
            .Select(ts => new SlotInfo(ts.StartsAt, ts.DurationMinutes))
            .ToListAsync(cancellationToken);

        if (candidates.Any(s => start < s.StartsAt.AddMinutes(s.DurationMinutes)))
        {
            throw new ConflictException(ErrorCodes.SlotOverlap,
                "Временной интервал пересекается с существующим слотом этого врача.", "startsAt");
        }
    }

    private static void EnsureEditable(SlotStatus status, string action)
    {
        if (status == SlotStatus.Booked)
        {
            throw new ConflictException(ErrorCodes.SlotNotAvailable,
                $"Нельзя {action} занятый слот: сначала освободите его.");
        }

        if (status == SlotStatus.Closed)
        {
            throw new ConflictException(ErrorCodes.SlotNotAvailable,
                $"Нельзя {action} закрытый слот: он уже в прошлом.");
        }
    }

    private static (DateTime Start, DateTime End) DayBounds(DateOnly date) =>
        (date.ToDateTime(TimeOnly.MinValue), date.AddDays(1).ToDateTime(TimeOnly.MinValue));

    private static SlotStatus SlotStatusFor(DoctorStatus doctorStatus) =>
        doctorStatus == DoctorStatus.Active ? SlotStatus.Available : SlotStatus.Blocked;

    // ExecuteUpdate/ExecuteDelete отдают исключение провайдера без обёртки DbUpdateException,
    // а SaveChanges оборачивает; проверяем оба случая
    private static bool IsUniqueViolation(Exception ex) =>
        ex is PostgresException { SqlState: "23505" }
        || ex.InnerException is PostgresException { SqlState: "23505" };

    private static NotFoundException SlotNotFound(Guid slotId) =>
        new(ErrorCodes.SlotNotFound, $"Слот с id {slotId} не найден.");

    private async Task<TimeSlotResponse> GetSlotAsync(Guid slotId, CancellationToken cancellationToken) =>
        await db.TimeSlots.AsNoTracking()
            .Where(ts => ts.Id == slotId)
            .Select(ts => new TimeSlotResponse(ts.Id, ts.DoctorId, ts.StartsAt, ts.DurationMinutes, ts.Status))
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw SlotNotFound(slotId);

    private static TimeSlotResponse ToResponse(TimeSlot s) =>
        new(s.Id, s.DoctorId, s.StartsAt, s.DurationMinutes, s.Status);
}
