using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Patients.Api.Data.Configurations;

public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(e => e.FirstName).IsRequired().HasMaxLength(50);
        builder.Property(e => e.LastName).IsRequired().HasMaxLength(50);
        builder.Property(e => e.MiddleName).HasMaxLength(50);
        builder.Property(e => e.BirthDate).HasColumnType("date");
        builder.Property(e => e.PhoneNumber).HasMaxLength(20);
        builder.Property(e => e.PoliceNumber).HasMaxLength(20);
        builder.Property(e => e.IsDeleted).HasDefaultValue(false);
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        
        builder.HasIndex(p => p.PoliceNumber).IsUnique()
            .HasFilter("\"PoliceNumber\" IS NOT NULL AND \"IsDeleted\" = false");
        builder.HasIndex(p => new
        {
            p.FirstName,
            p.LastName,
            p.MiddleName,
            p.BirthDate
        }).IsUnique()
        .HasFilter("\"PoliceNumber\" IS NULL AND \"IsDeleted\" = false");
        builder.ToTable("patients");
        
    }
}