using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class BookingConfig : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> b)
    {
        b.ToTable("bookings");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.ChargerId).HasColumnName("charger_id").IsRequired();

        b.Property(x => x.StartTime).HasColumnName("start_time").HasColumnType("timestamptz").IsRequired();
        b.Property(x => x.ExpiryTime).HasColumnName("expiry_time").HasColumnType("timestamptz").IsRequired();

        b.Property(x => x.BookingFee).HasColumnName("booking_fee").HasColumnType("numeric(12,2)").IsRequired();
        b.Property(x => x.DistanceKm).HasColumnName("distance_km").IsRequired();

        b.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(50)
            .HasDefaultValue(BookingStatus.Pending)
            .IsRequired();

        b.Property(x => x.BookingCode).HasColumnName("booking_code").HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.BookingCode).IsUnique();

        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Charger)
            .WithMany()
            .HasForeignKey(x => x.ChargerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Index để tìm nhanh booking Pending theo charger và user
        b.HasIndex(x => new { x.ChargerId, x.Status });
        b.HasIndex(x => new { x.UserId, x.Status });
    }
}
