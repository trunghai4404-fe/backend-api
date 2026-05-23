using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class PricingRuleConfig : IEntityTypeConfiguration<PricingRule>
{
    public void Configure(EntityTypeBuilder<PricingRule> b)
    {
        b.ToTable("pricing_rules");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        b.Property(x => x.Description).HasColumnName("description");
        b.Property(x => x.RuleType).HasColumnName("rule_type").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.ScopeType).HasColumnName("scope_type").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.StationId).HasColumnName("station_id");
        b.Property(x => x.ChargerId).HasColumnName("charger_id");
        b.Property(x => x.Priority).HasColumnName("priority").IsRequired();
        b.Property(x => x.Multiplier).HasColumnName("multiplier").HasColumnType("numeric(8,4)");
        b.Property(x => x.FixedPricePerKwh).HasColumnName("fixed_price_per_kwh").HasColumnType("numeric(12,2)");
        b.Property(x => x.MinPricePerKwh).HasColumnName("min_price_per_kwh").HasColumnType("numeric(12,2)");
        b.Property(x => x.MaxPricePerKwh).HasColumnName("max_price_per_kwh").HasColumnType("numeric(12,2)");
        b.Property(x => x.StartAt).HasColumnName("start_at").HasColumnType("timestamptz");
        b.Property(x => x.EndAt).HasColumnName("end_at").HasColumnType("timestamptz");
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true).IsRequired();
        b.Property(x => x.CreatedBy).HasColumnName("created_by");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");

        b.HasIndex(x => new { x.RuleType, x.ScopeType, x.IsActive });
        b.HasIndex(x => x.StationId);
        b.HasIndex(x => x.ChargerId);

        b.HasOne(x => x.Station)
            .WithMany()
            .HasForeignKey(x => x.StationId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Charger)
            .WithMany()
            .HasForeignKey(x => x.ChargerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
