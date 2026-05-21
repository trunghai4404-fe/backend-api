using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserMembershipConfig : IEntityTypeConfiguration<UserMembership>
{
    public void Configure(EntityTypeBuilder<UserMembership> b)
    {
        b.ToTable("user_memberships");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.TierId).HasColumnName("tier_id").IsRequired();
        b.Property(x => x.CurrentPoints).HasColumnName("current_points").HasDefaultValue(0);
        b.Property(x => x.LifetimePoints).HasColumnName("lifetime_points").HasDefaultValue(0);
        b.Property(x => x.RedeemedPoints).HasColumnName("redeemed_points").HasDefaultValue(0);
        b.Property(x => x.ExpiredPoints).HasColumnName("expired_points").HasDefaultValue(0);
        b.Property(x => x.LastEarnedPointsAt).HasColumnName("last_earned_points_at").HasColumnType("timestamptz");
        b.Property(x => x.TierAchievedAt).HasColumnName("tier_achieved_at").HasColumnType("timestamptz");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");

        b.HasIndex(x => x.UserId).IsUnique();

        b.HasOne(x => x.User)
            .WithOne()
            .HasForeignKey<UserMembership>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Tier)
            .WithMany()
            .HasForeignKey(x => x.TierId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
