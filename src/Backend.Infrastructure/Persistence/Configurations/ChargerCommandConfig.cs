using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class ChargerCommandConfig : IEntityTypeConfiguration<ChargerCommand>
{
    public void Configure(EntityTypeBuilder<ChargerCommand> b)
    {
        b.ToTable("charger_commands");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.ChargerId).HasColumnName("charger_id").IsRequired();
        b.Property(x => x.SessionId).HasColumnName("session_id").IsRequired();

        b.Property(x => x.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(50).IsRequired();
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(50).IsRequired();

        b.Property(x => x.RequestedAt).HasColumnName("requested_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.AckedAt).HasColumnName("acked_at").HasColumnType("timestamptz");
        b.Property(x => x.FailedAt).HasColumnName("failed_at").HasColumnType("timestamptz");

        b.Property(x => x.RequestPayload).HasColumnName("request_payload");
        b.Property(x => x.ResponsePayload).HasColumnName("response_payload");
        b.Property(x => x.ErrorMessage).HasColumnName("error_message");

        b.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz").HasDefaultValueSql("now()");

        b.HasIndex(x => x.ChargerId);
        b.HasIndex(x => x.SessionId);
        b.HasIndex(x => new { x.ChargerId, x.Status });

        b.HasOne(x => x.Charger)
            .WithMany()
            .HasForeignKey(x => x.ChargerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Session)
            .WithMany()
            .HasForeignKey(x => x.SessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}