using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class ChargingTelemetryConfig : IEntityTypeConfiguration<ChargingTelemetry>
{
    public void Configure(EntityTypeBuilder<ChargingTelemetry> b)
    {
        b.ToTable("charging_telemetry");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        b.Property(x => x.ChargerId).HasColumnName("charger_id").IsRequired();
        b.Property(x => x.SessionId).HasColumnName("session_id").IsRequired();

        b.Property(x => x.Ts).HasColumnName("ts").HasColumnType("timestamptz").IsRequired();
        b.Property(x => x.Voltage).HasColumnName("voltage").HasColumnType("numeric(12,3)");
        b.Property(x => x.Current).HasColumnName("current").HasColumnType("numeric(12,3)");
        b.Property(x => x.PowerW).HasColumnName("power_w").HasColumnType("numeric(18,3)");

        b.Property(x => x.EnergyWhTotal).HasColumnName("energy_wh_total").HasColumnType("numeric(18,3)").IsRequired();

        b.Property(x => x.TemperatureC).HasColumnName("temperature_c").HasColumnType("numeric(12,3)");
        b.Property(x => x.PayloadJson).HasColumnName("payload_json");

        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasIndex(x => x.SessionId);
        b.HasIndex(x => new { x.ChargerId, x.Ts });

        b.HasOne(x => x.Charger).WithMany().HasForeignKey(x => x.ChargerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Session).WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
    }
}