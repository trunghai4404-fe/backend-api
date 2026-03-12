using Backend.Domain.Common;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class WalletTransaction : BaseEntity
{
    public Guid Id { get; set; }
    public Guid WalletId { get; set; }
    public Wallet Wallet { get; set; } = null!;

    public decimal Amount { get; set; } // (+) for topup, refund; (-) for payment
    public WalletTxType TxType { get; set; }

    public string? ReferenceId { get; set; } // e.g InvoiceId or Gateway Transaction Id
    public string? Description { get; set; }
}
