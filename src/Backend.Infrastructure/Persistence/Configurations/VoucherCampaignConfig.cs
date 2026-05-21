using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VoucherCampaignConfig : IEntityTypeConfiguration<VoucherCampaign>
{
    public void Configure(EntityTypeBuilder<VoucherCampaign> b)
    {
        b.ToTable("voucher_campaigns");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.VoucherTemplateId).HasColumnName("voucher_template_id").IsRequired();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(255).IsRequired();
        b.Property(x => x.AudienceType).HasColumnName("audience_type").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.AudienceConfigJson).HasColumnName("audience_config_json").HasColumnType("text");
        b.Property(x => x.SharedVoucherCode).HasColumnName("shared_voucher_code").HasMaxLength(100).IsRequired();
        b.Property(x => x.UseSharedCode).HasColumnName("use_shared_code").HasDefaultValue(true);
        b.Property(x => x.IssuedFrom).HasColumnName("issued_from").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.ExpiredAt).HasColumnName("expired_at").HasColumnType("timestamptz");
        b.Property(x => x.TotalTargetUsers).HasColumnName("total_target_users").HasDefaultValue(0);
        b.Property(x => x.IssuedCount).HasColumnName("issued_count").HasDefaultValue(0);
        b.Property(x => x.SkippedCount).HasColumnName("skipped_count").HasDefaultValue(0);
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.CreatedByUserId).HasColumnName("created_by_user_id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");

        b.HasIndex(x => new { x.Status, x.CreatedAt });
        b.HasIndex(x => x.SharedVoucherCode);

        b.HasOne(x => x.VoucherTemplate)
            .WithMany()
            .HasForeignKey(x => x.VoucherTemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.CreatedByUser)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
