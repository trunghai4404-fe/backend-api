using Backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Backend.Infrastructure.Persistence.Configurations;

public class WalletTransactionConfig : IEntityTypeConfiguration<WalletTransaction>
{
    public void Configure(EntityTypeBuilder<WalletTransaction> builder)
    {
        builder.HasKey(wt => wt.Id);

        builder.HasOne(wt => wt.Wallet)
               .WithMany()
               .HasForeignKey(wt => wt.WalletId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Property(wt => wt.Amount)
               .HasColumnType("numeric(18,2)");

        builder.Property(wt => wt.ReferenceId)
               .HasMaxLength(100);

        builder.Property(wt => wt.Description)
               .HasMaxLength(500);
    }
}
