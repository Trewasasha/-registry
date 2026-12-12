using System.ComponentModel.DataAnnotations;

namespace Doctors.Api.DTO;

public class AvailableSlotsRequest
{
    [Required(ErrorMessage = "Идентификатор врача обязателен.")]
    public Guid DoctorId { get; set; }

    [Required(ErrorMessage = "Дата обязательна.")]
    public DateOnly Date { get; set; }
}