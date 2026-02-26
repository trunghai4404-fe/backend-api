using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class UserRoleMapConfig : IEntityTypeConfiguration<UserRoleMap>
{
    public void Configure(EntityTypeBuilder<UserRoleMap> b)
    {
        b.ToTable("user_roles");
        b.HasKey(x => new { x.UserId, x.Role });

        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Role).HasColumnName("role");
        b.Property(x => x.CreatedAt).HasColumnName("created_at");

    }
}