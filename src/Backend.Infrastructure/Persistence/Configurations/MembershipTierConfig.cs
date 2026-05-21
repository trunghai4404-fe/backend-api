using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class MembershipTierConfig : IEntityTypeConfiguration<MembershipTier>
{
    public void Configure(EntityTypeBuilder<MembershipTier> b)
    {
        b.ToTable("membership_tiers");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        b.Property(x => x.Level).HasColumnName("level").IsRequired();
        b.Property(x => x.MinLifetimePoints).HasColumnName("min_lifetime_points").IsRequired();
        b.Property(x => x.PointMultiplier).HasColumnName("point_multiplier").HasColumnType("numeric(5,2)").HasDefaultValue(1m);
        b.Property(x => x.ChargingDiscountPercent).HasColumnName("charging_discount_percent").HasColumnType("numeric(5,2)").HasDefaultValue(0m);
        b.Property(x => x.BookingDiscountPercent).HasColumnName("booking_discount_percent").HasColumnType("numeric(5,2)").HasDefaultValue(0m);
        b.Property(x => x.PriorityBooking).HasColumnName("priority_booking").HasDefaultValue(false);
        b.Property(x => x.BenefitDescription).HasColumnName("benefit_description");
        b.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");

        b.HasIndex(x => x.Code).IsUnique();
        b.HasIndex(x => x.Level).IsUnique();

        b.HasData(
            new MembershipTier
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Code = "BRONZE",
                Name = "Bronze",
                Level = 0,
                MinLifetimePoints = 0,
                PointMultiplier = 1.00m,
                ChargingDiscountPercent = 0m,
                BookingDiscountPercent = 0m,
                PriorityBooking = false,
                BenefitDescription = "Hang mac dinh",
                IsActive = true,
                CreatedAt = DateTimeOffset.UnixEpoch,
                UpdatedAt = null
            },
            new MembershipTier
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Code = "SILVER",
                Name = "Silver",
                Level = 1,
                MinLifetimePoints = 50000,
                PointMultiplier = 1.10m,
                ChargingDiscountPercent = 2m,
                BookingDiscountPercent = 5m,
                PriorityBooking = false,
                BenefitDescription = "Tich diem nhanh hon va giam nhe phi dich vu",
                IsActive = true,
                CreatedAt = DateTimeOffset.UnixEpoch,
                UpdatedAt = null
            },
            new MembershipTier
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Code = "GOLD",
                Name = "Gold",
                Level = 2,
                MinLifetimePoints = 200000,
                PointMultiplier = 1.25m,
                ChargingDiscountPercent = 5m,
                BookingDiscountPercent = 10m,
                PriorityBooking = true,
                BenefitDescription = "Nhan diem x1.25, uu tien booking va giam phi tot hon",
                IsActive = true,
                CreatedAt = DateTimeOffset.UnixEpoch,
                UpdatedAt = null
            },
            new MembershipTier
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                Code = "PLATINUM",
                Name = "Platinum",
                Level = 3,
                MinLifetimePoints = 500000,
                PointMultiplier = 1.50m,
                ChargingDiscountPercent = 8m,
                BookingDiscountPercent = 15m,
                PriorityBooking = true,
                BenefitDescription = "Hang cao nhat voi uu dai diem, sac va booking",
                IsActive = true,
                CreatedAt = DateTimeOffset.UnixEpoch,
                UpdatedAt = null
            });
    }
}
