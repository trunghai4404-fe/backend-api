using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class InvoiceConfig : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        b.ToTable("invoices");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.SessionId).HasColumnName("session_id").IsRequired();
        b.HasIndex(x => x.SessionId).IsUnique();

        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.OriginalAmount).HasColumnName("original_amount").HasColumnType("numeric(12,2)").IsRequired();
        b.Property(x => x.DiscountAmount).HasColumnName("discount_amount").HasColumnType("numeric(12,2)").HasDefaultValue(0m);
        b.Property(x => x.UserVoucherId).HasColumnName("user_voucher_id");
        b.Property(x => x.Amount).HasColumnName("amount").HasColumnType("numeric(12,2)").IsRequired();
        b.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(10).HasDefaultValue("VND");

        b.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(50)
            .HasDefaultValue(InvoiceStatus.UNPAID)
            .IsRequired();

        b.Property(x => x.PaidAt).HasColumnName("paid_at").HasColumnType("timestamptz");

        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasOne(x => x.AppliedUserVoucher)
            .WithMany()
            .HasForeignKey(x => x.UserVoucherId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
