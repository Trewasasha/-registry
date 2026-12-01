using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Api.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("user");

        builder.HasKey(e => e.Id).HasName("pk_user");
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.Username).HasColumnName("username").IsRequired().HasMaxLength(50);
        builder.Property(e => e.PasswordHash).HasColumnName("password_hash").IsRequired().HasMaxLength(255);
        builder.Property(e => e.RoleId).HasColumnName("role_id");
        builder.Property(e => e.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValue(true);

        builder.HasIndex(e => e.Username).IsUnique().HasDatabaseName("ux_user_username");
        builder.HasIndex(e => e.RoleId).HasDatabaseName("ix_user_role_id");

        builder.HasOne(e => e.Role)
            .WithMany(e => e.Users)
            .HasForeignKey(e => e.RoleId)
            .HasConstraintName("fk_user_role_role_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
