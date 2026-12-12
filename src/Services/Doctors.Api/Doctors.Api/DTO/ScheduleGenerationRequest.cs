using System.ComponentModel.DataAnnotations;

namespace Doctors.Api.DTO;

public class ScheduleGenerationRequest : IValidatableObject
{
    [Required(ErrorMessage = "Идентификатор врача обязателен.")]
    public Guid DoctorId { get; set; }

    [Required(ErrorMessage = "Дата начала формирования расписания обязательна.")]
    public DateOnly DateFrom { get; set; }

    [Required(ErrorMessage = "Дата окончания формирования расписания обязательна.")]
    public DateOnly DateTo { get; set; }

    [Required(ErrorMessage = "Список дней недели не может быть пустым.")]
    [MinLength(1, ErrorMessage = "Необходимо выбрать хотя бы один день недели.")]
    public List<DayOfWeek> DaysOfWeek { get; set; } = new();

    [Required(ErrorMessage = "Время начала приема обязательно.")]
    public TimeOnly StartTime { get; set; }

    [Required(ErrorMessage = "Время окончания приема обязательно.")]
    public TimeOnly EndTime { get; set; }

    [Required(ErrorMessage = "Длительность слота обязательна.")]
    [Range(10, 480, ErrorMessage = "Длительность слота должна быть от 10 до 480 минут.")]
    public int DurationMinutes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Проверка: дата начала не может быть позже даты окончания
        if (DateFrom > DateTo)
        {
            yield return new ValidationResult(
                "Дата начала не может быть позже даты окончания.", 
                new[] { nameof(DateFrom), nameof(DateTo) });
        }

        // Проверка: время начала должно быть строго раньше времени окончания
        if (StartTime >= EndTime)
        {
            yield return new ValidationResult(
                "Время начала приема должно быть строго раньше времени окончания.", 
                new[] { nameof(StartTime), nameof(EndTime) });
        }
    }
}