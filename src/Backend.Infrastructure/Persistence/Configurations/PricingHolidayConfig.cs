using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class PricingHolidayConfig : IEntityTypeConfiguration<PricingHoliday>
{
    public void Configure(EntityTypeBuilder<PricingHoliday> b)
    {
        b.ToTable("pricing_holidays");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.PricingRuleId).HasColumnName("pricing_rule_id").IsRequired();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        b.Property(x => x.HolidayDate).HasColumnName("holiday_date").HasColumnType("date").IsRequired();
        b.Property(x => x.StartTime).HasColumnName("start_time").HasColumnType("time");
        b.Property(x => x.EndTime).HasColumnName("end_time").HasColumnType("time");
        b.Property(x => x.Multiplier).HasColumnName("multiplier").HasColumnType("numeric(8,4)").HasDefaultValue(1m);
        b.Property(x => x.FixedPricePerKwh).HasColumnName("fixed_price_per_kwh").HasColumnType("numeric(12,2)");

        b.HasIndex(x => x.PricingRuleId);
        b.HasIndex(x => x.HolidayDate);
        b.HasOne(x => x.PricingRule)
            .WithMany(x => x.Holidays)
            .HasForeignKey(x => x.PricingRuleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
