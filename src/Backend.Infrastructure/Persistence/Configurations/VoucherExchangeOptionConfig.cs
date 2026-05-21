using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VoucherExchangeOptionConfig : IEntityTypeConfiguration<VoucherExchangeOption>
{
    public void Configure(EntityTypeBuilder<VoucherExchangeOption> b)
    {
        b.ToTable("voucher_exchange_options");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.VoucherTemplateId).HasColumnName("voucher_template_id").IsRequired();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        b.Property(x => x.PointsRequired).HasColumnName("points_required").IsRequired();
        b.Property(x => x.QuantityLimit).HasColumnName("quantity_limit");
        b.Property(x => x.RedeemedCount).HasColumnName("redeemed_count").HasDefaultValue(0);
        b.Property(x => x.RequiredTierId).HasColumnName("required_tier_id");
        b.Property(x => x.ValidDays).HasColumnName("valid_days").HasDefaultValue(30);
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        b.Property(x => x.StartAt).HasColumnName("start_at").HasColumnType("timestamptz");
        b.Property(x => x.EndAt).HasColumnName("end_at").HasColumnType("timestamptz");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasIndex(x => x.IsActive);

        b.HasOne(x => x.VoucherTemplate)
            .WithMany()
            .HasForeignKey(x => x.VoucherTemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.RequiredTier)
            .WithMany()
            .HasForeignKey(x => x.RequiredTierId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
