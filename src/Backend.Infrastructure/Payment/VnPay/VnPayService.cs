using Backend.Application.DTOs.Payment;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Payment.VnPay;

public class VnPayService : IVnPayService
{
    private readonly VnPayConfig _config;
    private readonly IPaymentTransactionRepository _paymentRepo;
    private readonly IWalletRepository _walletRepo;
    private readonly IInvoiceRepository _invoiceRepo;
    private readonly IChargingSessionRepository _sessionRepo;
    private readonly ILogger<VnPayService> _logger;
    private readonly Backend.Application.Services.NotificationService _notifications;
    private readonly Backend.Application.Services.LoyaltyService _loyalty;

    public VnPayService(
        IOptions<VnPayConfig> config,
        IPaymentTransactionRepository paymentRepo,
        IWalletRepository walletRepo,
        IInvoiceRepository invoiceRepo,
        IChargingSessionRepository sessionRepo,
        ILogger<VnPayService> logger,
        Backend.Application.Services.NotificationService notifications,
        Backend.Application.Services.LoyaltyService loyalty)
    {
        _config = config.Value;
        _paymentRepo = paymentRepo;
        _walletRepo = walletRepo;
        _invoiceRepo = invoiceRepo;
        _sessionRepo = sessionRepo;
        _logger = logger;
        _notifications = notifications;
        _loyalty = loyalty;
    }

    public string CreatePaymentUrl(PaymentTransaction transaction, string clientIpAddress)
    {
        var vnpay = new VnPayLibrary();

        vnpay.AddRequestData("vnp_Version", _config.Version);
        vnpay.AddRequestData("vnp_Command", _config.Command);
        vnpay.AddRequestData("vnp_TmnCode", _config.TmnCode);
        vnpay.AddRequestData("vnp_Amount", ToVnPayAmount(transaction.Amount).ToString());
        vnpay.AddRequestData("vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss"));
        vnpay.AddRequestData("vnp_CurrCode", _config.CurrCode);
        vnpay.AddRequestData("vnp_IpAddr", clientIpAddress);
        vnpay.AddRequestData("vnp_Locale", _config.Locale);

        var orderInfoPrefix = transaction.Type == PaymentType.INVOICE_PAYMENT
            ? "Thanh toán hóa đơn MS:"
            : "Thanh toán nạp tiền MS:";

        vnpay.AddRequestData("vnp_OrderInfo", orderInfoPrefix + transaction.Id.ToString("N"));
        vnpay.AddRequestData("vnp_OrderType", "other");
        vnpay.AddRequestData("vnp_ReturnUrl", _config.ReturnUrl);
        vnpay.AddRequestData("vnp_TxnRef", transaction.Id.ToString("N"));

        return vnpay.CreateRequestUrl(_config.BaseUrl, _config.HashSecret);
    }

    public async Task<VnPayIpnResponse> ProcessIpnAsync(IEnumerable<KeyValuePair<string, string>> query, CancellationToken ct)
    {
        var vnpay = new VnPayLibrary();
        vnpay.BindResponseData(query);

        var queryDict = query.ToDictionary(k => k.Key, v => v.Value);

        string vnp_SecureHash = queryDict.GetValueOrDefault("vnp_SecureHash") ?? "";
        string vnp_TxnRef = queryDict.GetValueOrDefault("vnp_TxnRef") ?? "";
        string vnp_ResponseCode = queryDict.GetValueOrDefault("vnp_ResponseCode") ?? "";
        string vnp_TransactionStatus = queryDict.GetValueOrDefault("vnp_TransactionStatus") ?? "";
        string vnp_TransactionNo = queryDict.GetValueOrDefault("vnp_TransactionNo") ?? "";
        string vnpAmountStr = queryDict.GetValueOrDefault("vnp_Amount") ?? "0";

        if (string.IsNullOrWhiteSpace(vnp_SecureHash) ||
            string.IsNullOrWhiteSpace(vnp_TxnRef) ||
            string.IsNullOrWhiteSpace(vnp_ResponseCode) ||
            string.IsNullOrWhiteSpace(vnp_TransactionStatus) ||
            string.IsNullOrWhiteSpace(vnpAmountStr))
        {
            _logger.LogWarning("VnPay IPN missing required parameters. TxnRef: {TxnRef}", vnp_TxnRef);
            return new VnPayIpnResponse("99", "Missing required parameters");
        }

        if (!vnpay.ValidateSignature(vnp_SecureHash, _config.HashSecret))
        {
            _logger.LogWarning("VnPay IPN invalid signature. TxnRef: {TxnRef}", vnp_TxnRef);
            return new VnPayIpnResponse("97", "Invalid Signature");
        }

        if (!Guid.TryParseExact(vnp_TxnRef, "N", out Guid txnId))
        {
            return new VnPayIpnResponse("01", "Order not found");
        }

        var transaction = await _paymentRepo.FindByIdAsync(txnId, ct);
        if (transaction == null)
        {
            return new VnPayIpnResponse("01", "Order not found");
        }

        if (!long.TryParse(vnpAmountStr, out long vnp_Amount))
        {
            return new VnPayIpnResponse("04", "Invalid amount");
        }

        long expectedAmount = ToVnPayAmount(transaction.Amount);
        if (vnp_Amount != expectedAmount)
        {
            _logger.LogWarning(
                "VnPay IPN invalid amount. TxnRef: {TxnRef}, VnPayAmount: {VnPayAmount}, ExpectedAmount: {ExpectedAmount}, TransactionAmount: {TransactionAmount}",
                vnp_TxnRef,
                vnp_Amount,
                expectedAmount,
                transaction.Amount);
            return new VnPayIpnResponse("04", "Invalid amount");
        }

        if (transaction.Status != PaymentStatus.PENDING)
        {
            if (transaction.Status == PaymentStatus.SUCCESS &&
                transaction.Type == PaymentType.INVOICE_PAYMENT &&
                transaction.TargetId.HasValue)
            {
                await MarkPaidInvoiceSessionCompleteAsync(transaction.TargetId.Value, ct);
                var paidInvoice = await _invoiceRepo.FindByIdAsync(transaction.TargetId.Value, ct);
                if (paidInvoice != null)
                {
                    await _loyalty.MarkInvoiceVoucherUsedAsync(paidInvoice, ct);
                    await _loyalty.AwardPointsForPaidInvoiceAsync(paidInvoice, ct);
                }
                await _sessionRepo.SaveChangesAsync(ct);
            }

            return new VnPayIpnResponse("02", "Order already confirmed");
        }

        transaction.ProviderTransactionId = vnp_TransactionNo;

        string? notificationTitle = null;
        string? notificationBody = null;
        Invoice? invoicePaidForPoints = null;

        if (vnp_ResponseCode == "00" && vnp_TransactionStatus == "00")
        {
            transaction.Status = PaymentStatus.SUCCESS;

            if (transaction.Type == PaymentType.TOPUP)
            {
                var wallet = await _walletRepo.GetOrCreateByUserIdAsync(transaction.UserId, ct);
                wallet.Balance += transaction.Amount;

                await _walletRepo.AddTransactionAsync(new WalletTransaction
                {
                    WalletId = wallet.Id,
                    Amount = transaction.Amount,
                    TxType = WalletTxType.TOPUP,
                    ReferenceId = "VNPAY-" + transaction.Id.ToString("N"),
                    Description = "Nap qua VNPay TxnId:" + vnp_TransactionNo
                }, ct);

                notificationTitle = "Nap tien thanh cong";
                notificationBody = $"Ban da nap thanh cong {transaction.Amount:N0} VND vao vi qua VNPAY.";
            }
            else if (transaction.Type == PaymentType.INVOICE_PAYMENT && transaction.TargetId.HasValue)
            {
                var invoice = await _invoiceRepo.FindByIdAsync(transaction.TargetId.Value, ct);
                if (invoice != null)
                {
                    var alreadyPaid = invoice.Status == InvoiceStatus.PAID;
                    if (!alreadyPaid)
                    {
                        invoice.Status = InvoiceStatus.PAID;
                        invoice.PaidAt = DateTime.UtcNow;
                    }

                    var session = await _sessionRepo.FindByIdAsync(invoice.SessionId, ct);
                    if (session != null && session.State == SessionState.BILLED)
                    {
                        session.State = SessionState.COMPLETE;
                    }

                    if (!alreadyPaid)
                    {
                        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(transaction.UserId, ct);
                        await _walletRepo.AddTransactionAsync(new WalletTransaction
                        {
                            WalletId = wallet.Id,
                            Amount = -transaction.Amount,
                            TxType = WalletTxType.PAYMENT,
                            ReferenceId = "INV-" + invoice.Id.ToString("N"),
                            Description = "Thanh toán hóa đơn qua VNPay"
                        }, ct);

                        notificationTitle = "Thanh toán hóa đơn thành công";
                        notificationBody = $"Bạn đã thanh toán thành công {transaction.Amount:N0} đ cho hóa đơn sạc qua VNPay.";
                    }

                    await _loyalty.MarkInvoiceVoucherUsedAsync(invoice, ct);
                    invoicePaidForPoints = invoice;
                }
            }
        }
        else
        {
            transaction.Status = PaymentStatus.FAILED;
        }

        await _paymentRepo.SaveChangesAsync(ct);
        await _walletRepo.SaveChangesAsync(ct);

        if (invoicePaidForPoints != null)
        {
            await _loyalty.AwardPointsForPaidInvoiceAsync(invoicePaidForPoints, ct);
        }

        if (notificationTitle != null && notificationBody != null)
        {
            try
            {
                await _notifications.SendPushNotificationAsync(
                    transaction.UserId,
                    notificationTitle,
                    notificationBody,
                    Backend.Domain.Enums.NotificationType.PAYMENT,
                    null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send VnPay payment notification. TxnRef: {TxnRef}", vnp_TxnRef);
            }
        }

        return new VnPayIpnResponse("00", "Confirm Success");
    }

    private static long ToVnPayAmount(decimal amount)
    {
        var vndAmount = decimal.Round(amount, 0, MidpointRounding.AwayFromZero);
        return checked((long)(vndAmount * 100m));
    }

    private async Task MarkPaidInvoiceSessionCompleteAsync(Guid invoiceId, CancellationToken ct)
    {
        var invoice = await _invoiceRepo.FindByIdAsync(invoiceId, ct);
        if (invoice == null || invoice.Status != InvoiceStatus.PAID)
        {
            return;
        }

        var session = await _sessionRepo.FindByIdAsync(invoice.SessionId, ct);
        if (session != null && session.State == SessionState.BILLED)
        {
            session.State = SessionState.COMPLETE;
        }
    }
}
