using System.ComponentModel.DataAnnotations;

namespace Doctors.Api.DTO;

public class TimeSlotRequest
{
    [Required]
    public Guid DoctorId { get; set; }
    
    [Required]
    public DateTime StartsAt { get; set; }
    
    [Required]
    [Range(10, 480)]
    public int DurationMinutes { get; set; }
}