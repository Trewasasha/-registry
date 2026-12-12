using System.ComponentModel.DataAnnotations;

namespace Doctors.Api.DTO;

/// <summary>Изменение времени и длительности существующего слота (врач не меняется).</summary>
public class SlotUpdateRequest
{
    [Required(ErrorMessage = "Время начала слота обязательно.")]
    public DateTime? StartsAt { get; set; }

    [Required(ErrorMessage = "Длительность слота обязательна.")]
    [Range(10, 480, ErrorMessage = "Длительность слота должна быть от 10 до 480 минут.")]
    public int? DurationMinutes { get; set; }
}