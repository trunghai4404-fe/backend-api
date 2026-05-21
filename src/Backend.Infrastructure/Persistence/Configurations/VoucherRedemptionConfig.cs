using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class VoucherRedemptionConfig : IEntityTypeConfiguration<VoucherRedemption>
{
    public void Configure(EntityTypeBuilder<VoucherRedemption> b)
    {
        b.ToTable("voucher_redemptions");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.ExchangeOptionId).HasColumnName("exchange_option_id").IsRequired();
        b.Property(x => x.UserVoucherId).HasColumnName("user_voucher_id");
        b.Property(x => x.PointsUsed).HasColumnName("points_used").IsRequired();
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.RedeemedAt).HasColumnName("redeemed_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.UserId, x.RedeemedAt });
        b.HasIndex(x => x.UserVoucherId).IsUnique();

        b.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.ExchangeOption)
            .WithMany()
            .HasForeignKey(x => x.ExchangeOptionId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.UserVoucher)
            .WithOne()
            .HasForeignKey<VoucherRedemption>(x => x.UserVoucherId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
