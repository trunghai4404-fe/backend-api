using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VehicleModelConfig : IEntityTypeConfiguration<VehicleModel>
{
    public void Configure(EntityTypeBuilder<VehicleModel> b)
    {
        b.ToTable("vehicle_models");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.Brand)
            .HasColumnName("brand").HasMaxLength(100).IsRequired();
        b.Property(x => x.ModelName)
            .HasColumnName("model_name").HasMaxLength(100).IsRequired();
        b.Property(x => x.BatteryCapacityKwh)
            .HasColumnName("battery_capacity_kwh").IsRequired();
        b.Property(x => x.EnergyConsumptionKwhPerKm)
            .HasColumnName("energy_consumption_kwh_per_km").IsRequired();
        b.Property(x => x.ImageUrl)
            .HasColumnName("image_url").HasMaxLength(500);
        b.Property(x => x.IsActive)
            .HasColumnName("is_active").HasDefaultValue(true);
        b.Property(x => x.CreatedAt)
            .HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.Brand, x.ModelName }).IsUnique();
    }
}
