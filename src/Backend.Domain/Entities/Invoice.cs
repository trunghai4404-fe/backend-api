using System.Dynamic;
using Backend.Domain.Common;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Invoice : BaseEntity
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public ChargingSession Session { get; set; } = null!;
    public Guid UserId { get; set; }
    public decimal OriginalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public Guid? UserVoucherId { get; set; }
    public UserVoucher? AppliedUserVoucher { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public InvoiceStatus Status { get; set; } = InvoiceStatus.UNPAID;
    public DateTime? PaidAt { get; set; }
}
