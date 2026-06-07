using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class StationSuggestionLogConfig : IEntityTypeConfiguration<StationSuggestionLog>
{
    public void Configure(EntityTypeBuilder<StationSuggestionLog> b)
    {
        b.ToTable("station_suggestion_logs");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.StationId).HasColumnName("station_id");
        b.Property(x => x.NotificationId).HasColumnName("notification_id");
        
        b.Property(x => x.UserLatitude).HasColumnName("user_latitude").HasColumnType("numeric(10,6)").IsRequired();
        b.Property(x => x.UserLongitude).HasColumnName("user_longitude").HasColumnType("numeric(10,6)").IsRequired();
        b.Property(x => x.DistanceKm).HasColumnName("distance_km").HasColumnType("numeric(10,2)").IsRequired();
        b.Property(x => x.AvailableChargers).HasColumnName("available_chargers").IsRequired();
        
        b.Property(x => x.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
        b.Property(x => x.SentAt).HasColumnName("sent_at");
        b.Property(x => x.OpenedAt).HasColumnName("opened_at");
        
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");

        // Indexes
        b.HasIndex(x => x.UserId);
        b.HasIndex(x => x.StationId);
        b.HasIndex(x => x.SentAt);
        
        // Composite indexes
        b.HasIndex(x => new { x.UserId, x.SentAt });
        b.HasIndex(x => new { x.UserId, x.StationId, x.SentAt });

        b.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Station)
            .WithMany()
            .HasForeignKey(x => x.StationId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasOne(x => x.Notification)
            .WithMany()
            .HasForeignKey(x => x.NotificationId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
