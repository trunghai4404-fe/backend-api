using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserNotificationPreferenceConfig : IEntityTypeConfiguration<UserNotificationPreference>
{
    public void Configure(EntityTypeBuilder<UserNotificationPreference> b)
    {
        b.ToTable("user_notification_preferences");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        
        b.Property(x => x.NearbyStationSuggestionEnabled)
            .HasColumnName("nearby_station_suggestion_enabled")
            .HasDefaultValue(true)
            .IsRequired();
            
        b.Property(x => x.PromotionEnabled)
            .HasColumnName("promotion_enabled")
            .HasDefaultValue(true)
            .IsRequired();
            
        b.Property(x => x.SessionEnabled)
            .HasColumnName("session_enabled")
            .HasDefaultValue(true)
            .IsRequired();
            
        b.Property(x => x.PaymentEnabled)
            .HasColumnName("payment_enabled")
            .HasDefaultValue(true)
            .IsRequired();

        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");

        b.HasIndex(x => x.UserId).IsUnique();

        b.HasOne(x => x.User)
            .WithOne()
            .HasForeignKey<UserNotificationPreference>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
