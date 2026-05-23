using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserConfig : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id");

        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(20);
        b.Property(x => x.PendingPhone).HasColumnName("pending_phone").HasMaxLength(20);

        b.Property(x => x.Email).HasColumnName("email").HasMaxLength(255);
        b.Property(x => x.PendingEmail).HasColumnName("pending_email").HasMaxLength(255);

        b.Property(x => x.FullName).HasColumnName("full_name").HasMaxLength(255);
        b.Property(x => x.AvatarUrl).HasColumnName("avatar_url").HasMaxLength(500);
        b.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired();

        b.Property(x => x.IsVerified).HasColumnName("is_verified");
        b.Property(x => x.IsActive).HasColumnName("is_active");

        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        b.Property(x => x.LastLoginAt).HasColumnName("last_login_at");

        b.Property(x => x.VehicleModelId).HasColumnName("vehicle_model_id");

        b.HasIndex(x => x.Phone).IsUnique();
        b.HasIndex(x => x.Email).IsUnique();

        b.HasMany(x => x.Roles).WithOne(x => x.User).HasForeignKey(x => x.UserId);

        b.HasOne(x => x.VehicleModel)
            .WithMany()
            .HasForeignKey(x => x.VehicleModelId)
            .OnDelete(DeleteBehavior.SetNull)
            .IsRequired(false);
    }
}
