using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.CompilerServices;

namespace Doctors.Api.Data;

public class DoctorDbContext(DbContextOptions<DoctorDbContext> options)
    : DbContext(options)
{
    public DbSet<Doctor> Doctors => Set<Doctor>();
    
    public DbSet<Specialty> Specialties => Set<Specialty>();
    
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {

        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.HasOne(d => d.Specialty)
                .WithMany()
                .HasForeignKey(d => d.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t => t.HasCheckConstraint(
                "ck_doctor_status",
                    $"status IN ({(int)DoctorStatus.Active}, {(int)DoctorStatus.OnVacation}, {(int)DoctorStatus.Dismissed})"));
            entity.Property(d => d.Status).HasDefaultValue(DoctorStatus.Active);

        });
        modelBuilder.Entity<TimeSlot>(entity =>
        {
            entity.HasOne(t => t.Doctor)
                .WithMany()
                .HasForeignKey(t => t.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "ck_time_slot_status",
                    $"status IN ({(int)SlotStatus.Available}, {(int)SlotStatus.Blocked}, {(int)SlotStatus.Booked}, {(int)SlotStatus.Closed})");
                t.HasCheckConstraint(
                    "ck_time_slot_duration",
                    "duration_minutes > 0");
            });
        
            entity.Property(t => t.Status).HasDefaultValue(SlotStatus.Available);
        });
        
    }
    
}