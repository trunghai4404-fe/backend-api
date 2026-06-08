using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;

namespace Backend.Infrastructure.Persistence.Configurations;

public class NotificationConfig : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b)
    {
        b.ToTable("notifications");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired(false);
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(255).IsRequired();
        b.Property(x => x.Body).HasColumnName("body").IsRequired();
        b.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(50);
        b.Property(x => x.Data).HasColumnName("data").HasColumnType("jsonb")
            .HasConversion(
                v => ConvertToDbJson(v),
                v => ConvertFromDbJson(v)
            );
        b.Property(x => x.IsSent).HasColumnName("is_sent").HasDefaultValue(false);
        b.Property(x => x.ScheduledAt).HasColumnName("scheduled_at");
        b.Property(x => x.SentAt).HasColumnName("sent_at");
        b.Property(x => x.IsRead).HasColumnName("is_read").HasDefaultValue(false);
        b.Property(x => x.ReadAt).HasColumnName("read_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");

        b.Property(x => x.StationId).HasColumnName("station_id").IsRequired(false);
        b.HasOne(x => x.Station).WithMany().HasForeignKey(x => x.StationId).OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(x => x.UserId);
        b.HasIndex(x => x.StationId);
        b.HasIndex(x => new { x.IsSent, x.ScheduledAt });
    }

    private static string? ConvertToDbJson(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if ((trimmed.StartsWith("{") && trimmed.EndsWith("}")) ||
            (trimmed.StartsWith("[") && trimmed.EndsWith("]")))
        {
            try
            {
                using var doc = JsonDocument.Parse(trimmed);
                return trimmed;
            }
            catch
            {
                // Not valid JSON object/array, fall through to serialize
            }
        }

        return JsonSerializer.Serialize(value);
    }

    private static string? ConvertFromDbJson(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        try
        {
            using var doc = JsonDocument.Parse(value);
            if (doc.RootElement.ValueKind == JsonValueKind.String)
            {
                return doc.RootElement.GetString();
            }
        }
        catch
        {
            // Parse failed, return as-is
        }

        return value;
    }
}
