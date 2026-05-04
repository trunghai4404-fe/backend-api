using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserDeviceConfig : IEntityTypeConfiguration<UserDevice>
{
    public void Configure(EntityTypeBuilder<UserDevice> b)
    {
        b.ToTable("user_devices");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.FcmToken).HasColumnName("fcm_token").HasMaxLength(500).IsRequired();
        b.Property(x => x.DeviceName).HasColumnName("device_name").HasMaxLength(255);
        b.Property(x => x.DeviceOs).HasColumnName("device_os").HasMaxLength(50);
        b.Property(x => x.LastUsedAt).HasColumnName("last_used_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");

        b.HasIndex(x => x.UserId);
        b.HasIndex(x => x.FcmToken);
    }
}
