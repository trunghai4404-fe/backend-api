using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class ChargerHeartbeatConfig : IEntityTypeConfiguration<ChargerHeartbeat>
{
    public void Configure(EntityTypeBuilder<ChargerHeartbeat> b)
    {
        b.ToTable("charger_heartbeats");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ChargerId).HasColumnName("charger_id").IsRequired();
        b.Property(x => x.Ts).HasColumnName("ts")
            .HasColumnType("timestamptz").IsRequired();
        b.Property(x => x.DeviceStatus).HasColumnName("device_status").HasMaxLength(50);
        b.Property(x => x.Rssi).HasColumnName("rssi");
        b.Property(x => x.FirmwareVersion).HasColumnName("firmware_version")
            .HasMaxLength(100);
        b.Property(x => x.IpAddress).HasColumnName("ip_address")
            .HasMaxLength(50);
        b.Property(x => x.PayloadJson).HasColumnName("payload_json");
        b.Property(x => x.CreatedAt).HasColumnName("created_at")
            .HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at")
            .HasColumnType("timestamptz").HasDefaultValueSql("now()");
        // Index quan trọng: query theo charger + thời gian
        b.HasIndex(x => new { x.ChargerId, x.Ts });
        b.HasOne(x => x.Charger).WithMany()
            .HasForeignKey(x => x.ChargerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}