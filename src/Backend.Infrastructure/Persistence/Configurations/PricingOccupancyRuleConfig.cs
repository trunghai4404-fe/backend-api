using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class PricingOccupancyRuleConfig : IEntityTypeConfiguration<PricingOccupancyRule>
{
    public void Configure(EntityTypeBuilder<PricingOccupancyRule> b)
    {
        b.ToTable("pricing_occupancy_rules");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.PricingRuleId).HasColumnName("pricing_rule_id").IsRequired();
        b.Property(x => x.MinOccupancyRate).HasColumnName("min_occupancy_rate").HasColumnType("numeric(5,2)").IsRequired();
        b.Property(x => x.MaxOccupancyRate).HasColumnName("max_occupancy_rate").HasColumnType("numeric(5,2)").IsRequired();
        b.Property(x => x.Multiplier).HasColumnName("multiplier").HasColumnType("numeric(8,4)").HasDefaultValue(1m);
        b.Property(x => x.Label).HasColumnName("label").HasMaxLength(100);

        b.HasIndex(x => x.PricingRuleId);
        b.HasOne(x => x.PricingRule)
            .WithMany(x => x.OccupancyRules)
            .HasForeignKey(x => x.PricingRuleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
