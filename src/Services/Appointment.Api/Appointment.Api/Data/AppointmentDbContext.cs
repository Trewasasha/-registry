using Microsoft.EntityFrameworkCore;
using Registry.Contracts.Appointments;

namespace Appointment.Api.Data;

public class AppointmentDbContext(
    DbContextOptions<AppointmentDbContext> options)
    : DbContext(options)
{
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Appointment>(entity =>
        {
            // Значения enum хранятся как integer.
            // HasConversion<string>() намеренно не используется.

            entity.Property(a => a.Id)
                .HasDefaultValueSql("gen_random_uuid()");

            entity.Property(a => a.CreatedAt)
                .HasDefaultValueSql("now()");

            // Связь записи с предыдущей записью при переносе.
            entity.HasOne(a => a.RescheduledFrom)
                .WithMany()
                .HasForeignKey(a => a.RescheduledFromId)
                .OnDelete(DeleteBehavior.Restrict);

            // Только одна активная запись на один слот.
            // Pending = 0, Confirmed = 1.
            entity.HasIndex(a => a.SlotId)
                .IsUnique()
                .HasFilter("status IN (0, 1)")
                .HasDatabaseName("ux_appointment_active_slot");

            entity.ToTable(table =>
            {
                // Допустимые статусы записи.
                table.HasCheckConstraint(
                    "ck_appointment_status",
                    "status IN (0, 1, 2, 3, 4, 5)");

                // Инициатор отмены:
                // Patient = 0, Clinic = 1, Doctor = 2.
                //
                // При отмене cancelled_by должен быть заполнен.
                // Для остальных статусов оба поля должны быть NULL.
                table.HasCheckConstraint(
                    "ck_appointment_cancel",
                    """
                    (
                        status = 3
                        AND cancelled_by IN (0, 1, 2)
                    )
                    OR
                    (
                        status <> 3
                        AND cancelled_by IS NULL
                        AND cancellation_reason IS NULL
                    )
                    """);
            });
        });
    }
}