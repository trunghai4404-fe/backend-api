using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VoucherTemplateConfig : IEntityTypeConfiguration<VoucherTemplate>
{
    public void Configure(EntityTypeBuilder<VoucherTemplate> b)
    {
        b.ToTable("voucher_templates");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        b.Property(x => x.Description).HasColumnName("description");
        b.Property(x => x.DiscountType).HasColumnName("discount_type").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.DiscountValue).HasColumnName("discount_value").HasColumnType("numeric(12,2)").IsRequired();
        b.Property(x => x.MaxDiscountAmount).HasColumnName("max_discount_amount").HasColumnType("numeric(12,2)");
        b.Property(x => x.MinInvoiceAmount).HasColumnName("min_invoice_amount").HasColumnType("numeric(12,2)");
        b.Property(x => x.ApplicableType).HasColumnName("applicable_type").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.UsageLimit).HasColumnName("usage_limit");
        b.Property(x => x.UsedCount).HasColumnName("used_count").HasDefaultValue(0);
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");

        b.HasIndex(x => x.Code).IsUnique();
    }
}
