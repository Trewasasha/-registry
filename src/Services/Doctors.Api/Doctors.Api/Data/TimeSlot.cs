using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Doctors.Api.Data;

[Table("time_slot")]
[Index(nameof(DoctorId), 
    nameof(StartsAt), 
    IsUnique = true, 
    Name = "ux_time_slot_doctor_start")]
[Index(nameof(DoctorId),
    nameof(StartsAt),
    nameof(Status),
    Name = "ix_time_slot_doctor_date")]
public class TimeSlot
{
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();
    
    [Column("doctor_id")]
    public Guid DoctorId { get; set; }
    
    [ForeignKey(nameof(DoctorId))]
    public Doctor Doctor { get; set; } = null!;
    
    [Column("starts_at", TypeName = "timestamp")]
    public DateTime StartsAt { get; set; }
    
    [Column("duration_minutes")]
    public int DurationMinutes { get; set; }

    [Column("status")]
    public SlotStatus Status { get; set; }
    
}