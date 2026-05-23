using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class PricingTimeWindowConfig : IEntityTypeConfiguration<PricingTimeWindow>
{
    public void Configure(EntityTypeBuilder<PricingTimeWindow> b)
    {
        b.ToTable("pricing_time_windows");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.PricingRuleId).HasColumnName("pricing_rule_id").IsRequired();
        b.Property(x => x.DayOfWeek).HasColumnName("day_of_week");
        b.Property(x => x.StartTime).HasColumnName("start_time").HasColumnType("time").IsRequired();
        b.Property(x => x.EndTime).HasColumnName("end_time").HasColumnType("time").IsRequired();
        b.Property(x => x.Multiplier).HasColumnName("multiplier").HasColumnType("numeric(8,4)").HasDefaultValue(1m);
        b.Property(x => x.FixedPricePerKwh).HasColumnName("fixed_price_per_kwh").HasColumnType("numeric(12,2)");
        b.Property(x => x.Label).HasColumnName("label").HasMaxLength(100);

        b.HasIndex(x => x.PricingRuleId);
        b.HasOne(x => x.PricingRule)
            .WithMany(x => x.TimeWindows)
            .HasForeignKey(x => x.PricingRuleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
