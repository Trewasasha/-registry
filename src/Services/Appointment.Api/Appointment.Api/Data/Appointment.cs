using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using Registry.Contracts.Appointments;

namespace Appointment.Api.Data;

[Table("appointment")]
[Index(nameof(SlotId), Name = "ix_appointment_slot")]
[Index(nameof(DoctorId), nameof(StartsAt), Name = "ix_appointment_doctor")]
[Index(nameof(PatientId), nameof(StartsAt), Name = "ix_appointment_patient")]
[Index(nameof(CreatedBy), Name = "ix_appointment_created_by")]
[Index(nameof(UpdatedBy), Name = "ix_appointment_updated_by")]
public class Appointment
{
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    // Логические ссылки на другие сервисы.
    // Внешние ключи на пациентов и врачей отсутствуют.
    [Column("patient_id")]
    public Guid PatientId { get; set; }

    [Column("doctor_id")]
    public Guid DoctorId { get; set; }

    [Column("slot_id")]
    public Guid SlotId { get; set; }

    // Время начала приёма на момент создания записи.
    [Column("starts_at", TypeName = "timestamp")]
    public DateTime StartsAt { get; set; }

    // Статус хранится в PostgreSQL как integer.
    [Column("status")]
    public AppointmentStatus Status { get; set; }

    [Column("cancellation_reason")]
    [MaxLength(100)]
    public string? CancellationReason { get; set; }

    // Инициатор отмены также хранится как integer.
    [Column("cancelled_by")]
    public CancelInitiator? CancelledBy { get; set; }

    [Column("created_at", TypeName = "timestamp")]
    public DateTime CreatedAt { get; set; }

    [Column("created_by")]
    public Guid CreatedBy { get; set; }

    [Column("updated_at", TypeName = "timestamp")]
    public DateTime? UpdatedAt { get; set; }

    [Column("updated_by")]
    public Guid? UpdatedBy { get; set; }

    [Column("rescheduled_from_id")]
    public Guid? RescheduledFromId { get; set; }

    [ForeignKey(nameof(RescheduledFromId))]
    public Appointment? RescheduledFrom { get; set; }
}