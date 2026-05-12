using Backend.Application.DTOs.Invoice;
using Backend.Application.Interfaces;
using Backend.Domain.Enums;

namespace Backend.Application.Services;

public class InvoiceService
{
    private readonly IInvoiceRepository _invoiceRepo;
    private readonly IWalletRepository _walletRepo;
    private readonly IChargingSessionRepository _sessionRepo;
    private readonly IVnPayService _vnPayService;
    private readonly IPaymentTransactionRepository _paymentRepo;
    private readonly IUserRepository _userRepo;

    public InvoiceService(
        IInvoiceRepository invoiceRepo,
        IWalletRepository walletRepo,
        IChargingSessionRepository sessionRepo,
        IVnPayService vnPayService,
        IPaymentTransactionRepository paymentRepo,
        IUserRepository userRepo)
    {
        _invoiceRepo = invoiceRepo;
        _walletRepo = walletRepo;
        _sessionRepo = sessionRepo;
        _vnPayService = vnPayService;
        _paymentRepo = paymentRepo;
        _userRepo = userRepo;
    }

    public async Task<InvoiceResponse?> GetInvoiceByIdAsync(Guid id, CancellationToken ct)
    {
        var invoice = await _invoiceRepo.FindByIdAsync(id, ct);
        if (invoice == null) return null;

        return await MapToResponseAsync(invoice, ct);
    }

    public async Task<PagedResult<InvoiceResponse>> SearchInvoicesAsync(
        Guid? userId,
        InvoiceStatus? status,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var (invoices, total) = await _invoiceRepo.SearchAsync(userId, status, from, to, page, pageSize, ct);

        var items = new List<InvoiceResponse>();
        foreach (var invoice in invoices)
        {
            items.Add(await MapToResponseAsync(invoice, ct));
        }

        return new PagedResult<InvoiceResponse>(page, pageSize, total, items);
    }

    public async Task<Backend.Application.DTOs.Payment.PaymentResponse> PayInvoiceVnPayAsync(Guid userId, Guid invoiceId, string clientIpAddress, CancellationToken ct)
    {
        var invoice = await _invoiceRepo.FindByIdAsync(invoiceId, ct)
            ?? throw new InvalidOperationException("Hóa đơn không tồn tại.");

        if (invoice.UserId != userId)
            throw new UnauthorizedAccessException("Bạn không có quyền thanh toán hóa đơn này.");

        if (invoice.Status == InvoiceStatus.PAID)
            throw new InvalidOperationException("Hóa đơn này đã được thanh toán.");

        var transaction = new Domain.Entities.PaymentTransaction
        {
            UserId = userId,
            Amount = NormalizeVndAmount(invoice.Amount),
            Provider = "VNPAY",
            Status = PaymentStatus.PENDING,
            Type = PaymentType.INVOICE_PAYMENT,
            TargetId = invoice.Id,
            Description = $"Thanh toán hóa đơn sạc qua VNPay"
        };

        await _paymentRepo.AddAsync(transaction, ct);
        await _paymentRepo.SaveChangesAsync(ct);

        string paymentUrl = _vnPayService.CreatePaymentUrl(transaction, clientIpAddress);

        return new Backend.Application.DTOs.Payment.PaymentResponse(
            Success: true,
            Message: "Tạo link thanh toán hóa đơn VNPay thành công",
            PaymentUrl: paymentUrl,
            TransactionId: transaction.Id
        );
    }

    public async Task<InvoiceResponse> PayInvoiceAsync(Guid userId, Guid invoiceId, CancellationToken ct)
    {
        var invoice = await _invoiceRepo.FindByIdAsync(invoiceId, ct)
            ?? throw new InvalidOperationException("Hóa đơn không tồn tại.");

        if (invoice.UserId != userId)
            throw new UnauthorizedAccessException("Bạn không có quyền thanh toán hóa đơn này.");

        if (invoice.Status == InvoiceStatus.PAID)
            throw new InvalidOperationException("Hóa đơn này đã được thanh toán.");

        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(userId, ct);

        if (wallet.Balance < invoice.Amount)
            throw new InvalidOperationException("Số dư ví không đủ để thanh toán hóa đơn.");

        wallet.Balance -= invoice.Amount;

        invoice.Status = InvoiceStatus.PAID;
        invoice.PaidAt = DateTime.UtcNow;

        var tx = new Domain.Entities.WalletTransaction
        {
            WalletId = wallet.Id,
            Amount = -invoice.Amount, // negative for payment
            TxType = WalletTxType.PAYMENT,
            ReferenceId = "INV-" + invoice.Id.ToString("N"),
            Description = $"Thanh toán hóa đơn sạc {invoice.Id.ToString("N")[..8]}"
        };

        var session = await _sessionRepo.FindByIdAsync(invoice.SessionId, ct);
        if (session != null && session.State == SessionState.BILLED)
        {
            session.State = SessionState.COMPLETE;
            await _sessionRepo.SaveChangesAsync(ct);
        }

        await _walletRepo.AddTransactionAsync(tx, ct);

        // Save all changes in the current context
        await _walletRepo.SaveChangesAsync(ct);

        return await MapToResponseAsync(invoice, ct);
    }

    private async Task<InvoiceResponse> MapToResponseAsync(Domain.Entities.Invoice invoice, CancellationToken ct)
    {
        var user = await _userRepo.FindByIdAsync(invoice.UserId, ct);
        var userDto = user != null ? new Backend.Application.DTOs.Users.UserMeResponse(
            user.Id,
            user.Phone,
            user.Email,
            user.FullName,
            user.IsVerified,
            user.IsActive,
            await _userRepo.GetUserRolesAsync(user.Id, ct),
            null
        ) : throw new InvalidOperationException("User không tồn tại.");

        return new InvoiceResponse(
            invoice.Id,
            invoice.SessionId,
            userDto,
            invoice.Amount,
            invoice.Currency,
            invoice.Status,
            invoice.PaidAt,
            invoice.CreatedAt,
            invoice.UpdatedAt
        );
    }

    public async Task DeleteAsync(Guid invoiceId, CancellationToken ct)
    {
        var invoice = await _invoiceRepo.FindByIdAsync(invoiceId, ct)
            ?? throw new InvalidOperationException("Hóa đơn không tồn tại.");

        if (invoice.Status == InvoiceStatus.PAID)
            throw new InvalidOperationException("Không thể xóa hóa đơn đã được thanh toán.");

        await _invoiceRepo.DeleteAsync(invoiceId, ct);
    }
    private static decimal NormalizeVndAmount(decimal amount)
    {
        return decimal.Round(amount, 0, MidpointRounding.AwayFromZero);
    }
}
