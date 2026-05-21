using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class PointTransactionConfig : IEntityTypeConfiguration<PointTransaction>
{
    public void Configure(EntityTypeBuilder<PointTransaction> b)
    {
        b.ToTable("point_transactions");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.MembershipId).HasColumnName("membership_id").IsRequired();
        b.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.Points).HasColumnName("points").IsRequired();
        b.Property(x => x.BalanceAfter).HasColumnName("balance_after").IsRequired();
        b.Property(x => x.SourceType).HasColumnName("source_type").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.SourceId).HasColumnName("source_id");
        b.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        b.Property(x => x.ExpiredAt).HasColumnName("expired_at").HasColumnType("timestamptz");
        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasIndex(x => new { x.UserId, x.CreatedAt });
        b.HasIndex(x => new { x.SourceType, x.SourceId });

        b.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(x => x.Membership)
            .WithMany()
            .HasForeignKey(x => x.MembershipId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
