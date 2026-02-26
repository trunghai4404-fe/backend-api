using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class OtpRequestConfig : IEntityTypeConfiguration<OtpRequest>
{
    public void Configure(EntityTypeBuilder<OtpRequest> b)
    {
        b.ToTable("otp_requests");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Purpose).HasColumnName("purpose").HasMaxLength(50);
        b.Property(x => x.CodeHash).HasColumnName("code_hash").IsRequired();
        b.Property(x => x.ExpiredAt).HasColumnName("expired_at");
        b.Property(x => x.AttemptCount).HasColumnName("attempt_count");
        b.Property(x => x.VerifiedAt).HasColumnName("verified_at");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");

        b.HasIndex(x => new { x.UserId, x.Purpose, x.CreatedAt });
    }
}
