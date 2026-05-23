using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class NotificationReadStatusConfig : IEntityTypeConfiguration<NotificationReadStatus>
{
    public void Configure(EntityTypeBuilder<NotificationReadStatus> b)
    {
        b.ToTable("notification_read_statuses");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.NotificationId).HasColumnName("notification_id").IsRequired();
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.ReadAt).HasColumnName("read_at").IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");

        b.HasIndex(x => new { x.NotificationId, x.UserId }).IsUnique();
        b.HasIndex(x => x.UserId);
    }
}
