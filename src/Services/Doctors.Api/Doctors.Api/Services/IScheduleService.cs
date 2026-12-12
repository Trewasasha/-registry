using Doctors.Api.DTO;

namespace Doctors.Api.Services;

public interface IScheduleService
{
    // Возвращает количество успешно созданных слотов
    Task<int> GenerateScheduleAsync(ScheduleGenerationRequest request, CancellationToken cancellationToken);

    Task<TimeSlotResponse> AddSlotAsync(TimeSlotRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<TimeSlotResponse>> GetAvailableSlotsAsync(AvailableSlotsRequest request, CancellationToken cancellationToken);

    // Все слоты врача за день, в любых статусах (для ручной корректировки)
    Task<IReadOnlyList<TimeSlotResponse>> GetSlotsByDateAsync(AvailableSlotsRequest request, CancellationToken cancellationToken);

    Task<TimeSlotResponse> GetSlotByIdAsync(Guid slotId, CancellationToken cancellationToken);

    // Шаг 8: ручная корректировка
    Task<TimeSlotResponse> UpdateSlotAsync(Guid slotId, SlotUpdateRequest request, CancellationToken cancellationToken);

    Task<TimeSlotResponse> BlockSlotAsync(Guid slotId, CancellationToken cancellationToken);

    Task<TimeSlotResponse> UnblockSlotAsync(Guid slotId, CancellationToken cancellationToken);

    Task DeleteSlotAsync(Guid slotId, CancellationToken cancellationToken);

    Task<TimeSlotResponse> BookSlotAsync(Guid slotId, CancellationToken cancellationToken);

    Task<TimeSlotResponse> ReleaseSlotAsync(Guid slotId, CancellationToken cancellationToken);

    // Шаг 11: свободные и заблокированные слоты, время начала которых прошло, становятся Closed
    Task<int> ClosePastSlotsAsync(CancellationToken cancellationToken);
    
    Task<TimeSlotResponse> CloseSlotAsync(
        Guid slotId,
        CancellationToken cancellationToken);
}