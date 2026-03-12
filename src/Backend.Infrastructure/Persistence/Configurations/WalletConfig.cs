using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class WalletConfig : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.HasKey(w => w.Id);

        builder.HasOne(w => w.User)
               .WithOne()
               .HasForeignKey<Wallet>(w => w.UserId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.Property(w => w.Balance)
               .HasColumnType("numeric(18,2)")
               .HasDefaultValue(0);

        builder.Property(w => w.Version)
               .IsRowVersion()
               .HasColumnName("xmin");
    }
}
