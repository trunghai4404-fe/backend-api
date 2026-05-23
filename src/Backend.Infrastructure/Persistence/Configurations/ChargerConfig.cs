using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class ChargerConfig : IEntityTypeConfiguration<Charger>
{
    public void Configure(EntityTypeBuilder<Charger> b)
    {
        b.ToTable("chargers");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.StationId).HasColumnName("station_id").IsRequired();

        b.Property(x => x.ChargerCode).HasColumnName("charger_code").HasMaxLength(100).IsRequired();
        b.HasIndex(x => x.ChargerCode).IsUnique();

        b.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(255);
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(50).HasDefaultValue(ChargerStatus.AVAILABLE).IsRequired();
        b.Property(x => x.MaxPowerW).HasColumnName("max_power_w").IsRequired();
        b.Property(x => x.PricePerKwh).HasColumnName("price_per_kwh").HasColumnType("numeric(12,2)").IsRequired(); ;
        b.Property(x => x.DynamicPricingEnabled).HasColumnName("dynamic_pricing_enabled").HasDefaultValue(true).IsRequired();
        b.Property(x => x.LastSeenAt).HasColumnName("last_seen_at").HasColumnType("timestamptz"); ;
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()"); ;
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasOne(x => x.Station)
            .WithMany(s => s.Chargers)
            .HasForeignKey(x => x.StationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
