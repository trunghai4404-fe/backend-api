using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserVoucherConfig : IEntityTypeConfiguration<UserVoucher>
{
    public void Configure(EntityTypeBuilder<UserVoucher> b)
    {
        b.ToTable("user_vouchers");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.VoucherTemplateId).HasColumnName("voucher_template_id").IsRequired();
        b.Property(x => x.CampaignId).HasColumnName("campaign_id");
        b.Property(x => x.VoucherCode).HasColumnName("voucher_code").HasMaxLength(100).IsRequired();
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.IssuedFrom).HasColumnName("issued_from").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.ExpiredAt).HasColumnName("expired_at").HasColumnType("timestamptz");
        b.Property(x => x.UsedAt).HasColumnName("used_at").HasColumnType("timestamptz");
        b.Property(x => x.InvoiceId).HasColumnName("invoice_id");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasIndex(x => x.VoucherCode);
        b.HasIndex(x => new { x.UserId, x.VoucherCode }).IsUnique();
        b.HasIndex(x => new { x.UserId, x.Status });
        b.HasIndex(x => x.CampaignId);

        b.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.VoucherTemplate)
            .WithMany()
            .HasForeignKey(x => x.VoucherTemplateId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Campaign)
            .WithMany()
            .HasForeignKey(x => x.CampaignId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne(x => x.Invoice)
            .WithMany()
            .HasForeignKey(x => x.InvoiceId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
