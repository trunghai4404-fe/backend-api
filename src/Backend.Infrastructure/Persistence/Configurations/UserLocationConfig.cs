using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserLocationConfig : IEntityTypeConfiguration<UserLocation>
{
    public void Configure(EntityTypeBuilder<UserLocation> b)
    {
        b.ToTable("user_locations");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id).HasColumnName("id");
        b.Property(x => x.UserId).HasColumnName("user_id").IsRequired();
        b.Property(x => x.Latitude).HasColumnName("latitude").HasColumnType("numeric(10,6)").IsRequired();
        b.Property(x => x.Longitude).HasColumnName("longitude").HasColumnType("numeric(10,6)").IsRequired();
        b.Property(x => x.Accuracy).HasColumnName("accuracy").HasColumnType("numeric(10,2)");
        b.Property(x => x.Source).HasColumnName("source").HasMaxLength(50).IsRequired();
        b.Property(x => x.CreatedAt).HasColumnName("created_at");
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at");

        b.HasIndex(x => x.UserId).IsUnique();

        b.HasOne(x => x.User)
            .WithOne()
            .HasForeignKey<UserLocation>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
