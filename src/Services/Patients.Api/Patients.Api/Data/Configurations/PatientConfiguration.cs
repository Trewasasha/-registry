using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Patients.Api.Data.Configurations;

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("patient");

        builder.HasKey(p => p.Id).HasName("pk_patient");
        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.LastName).HasColumnName("last_name").IsRequired().HasMaxLength(100);
        builder.Property(p => p.FirstName).HasColumnName("first_name").IsRequired().HasMaxLength(100);
        builder.Property(p => p.MiddleName).HasColumnName("middle_name").HasMaxLength(100);
        builder.Property(p => p.BirthDate).HasColumnName("birth_date").HasColumnType("date");
        builder.Property(p => p.Phone).HasColumnName("phone").HasMaxLength(20);
        builder.Property(p => p.PolicyNumber).HasColumnName("policy_number").HasMaxLength(16);
        builder.Property(p => p.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);

        // Номер полиса уникален среди неудалённых пациентов.
        builder.HasIndex(p => p.PolicyNumber)
            .IsUnique()
            .HasDatabaseName("ux_patient_policy")
            .HasFilter("policy_number IS NOT NULL AND NOT is_deleted");

        // Без полиса — уникальна комбинация ФИО + дата рождения (NULL в отчестве считается значением).
        builder.HasIndex(p => new { p.LastName, p.FirstName, p.MiddleName, p.BirthDate })
            .IsUnique()
            .AreNullsDistinct(false)
            .HasDatabaseName("ux_patient_fio_no_policy")
            .HasFilter("policy_number IS NULL AND NOT is_deleted");

        // Индекс поиска по ФИО и дате рождения (лаб. №2, раздел 5).
        builder.HasIndex(p => new { p.LastName, p.FirstName, p.BirthDate })
            .HasDatabaseName("ix_patient_fio");
    }
}
