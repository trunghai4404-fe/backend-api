using Backend.Domain.Common;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class PaymentTransaction : BaseEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";

    // e.g. "VNPAY"
    public string Provider { get; set; } = "VNPAY";

    // VNPay transaction number
    public string? ProviderTransactionId { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.PENDING;

    public PaymentType Type { get; set; } = PaymentType.TOPUP;

    // For INVOICE_PAYMENT, TargetId will hold the InvoiceId
    public Guid? TargetId { get; set; }

    public string? Description { get; set; }
}
