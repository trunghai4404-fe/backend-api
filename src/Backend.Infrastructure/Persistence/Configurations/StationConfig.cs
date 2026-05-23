using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class StationConfig : IEntityTypeConfiguration<Station>
{
    public void Configure(EntityTypeBuilder<Station> b)
    {
        b.ToTable("stations", t => t.HasCheckConstraint("ck_stations_status_valid", "status IN ('ACTIVE', 'INACTIVE')"));
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        b.Property(x => x.Address).HasColumnName("address").IsRequired();
        b.Property(x => x.Lat).HasColumnName("lat").HasPrecision(10, 6);
        b.Property(x => x.Lng).HasColumnName("lng").HasPrecision(10, 6);
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasDefaultValue(StationStatus.ACTIVE).IsRequired();
        b.Property(x => x.DynamicPricingEnabled).HasColumnName("dynamic_pricing_enabled").HasDefaultValue(true).IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");
    }
}
