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

    public VnPayService(
        IOptions<VnPayConfig> config,
        IPaymentTransactionRepository paymentRepo,
        IWalletRepository walletRepo,
        IInvoiceRepository invoiceRepo,
        IChargingSessionRepository sessionRepo,
        ILogger<VnPayService> logger,
        Backend.Application.Services.NotificationService notifications)
    {
        _config = config.Value;
        _paymentRepo = paymentRepo;
        _walletRepo = walletRepo;
        _invoiceRepo = invoiceRepo;
        _sessionRepo = sessionRepo;
        _logger = logger;
        _notifications = notifications;
    }

    public string CreatePaymentUrl(PaymentTransaction transaction, string clientIpAddress)
    {
        var vnpay = new VnPayLibrary();

        vnpay.AddRequestData("vnp_Version", _config.Version);
        vnpay.AddRequestData("vnp_Command", _config.Command);
        vnpay.AddRequestData("vnp_TmnCode", _config.TmnCode);

        var amount = (long)(transaction.Amount * 100);
        vnpay.AddRequestData("vnp_Amount", amount.ToString());

        vnpay.AddRequestData("vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss"));
        vnpay.AddRequestData("vnp_CurrCode", _config.CurrCode);
        vnpay.AddRequestData("vnp_IpAddr", clientIpAddress);
        vnpay.AddRequestData("vnp_Locale", _config.Locale);

        string orderInfoPrefix = transaction.Type == PaymentType.INVOICE_PAYMENT ? "Thanh toan hoa don MS:" : "Thanh toan nap tien MS:";

        vnpay.AddRequestData("vnp_OrderInfo", orderInfoPrefix + transaction.Id.ToString("N"));
        vnpay.AddRequestData("vnp_OrderType", "other"); // default
        vnpay.AddRequestData("vnp_ReturnUrl", _config.ReturnUrl);
        vnpay.AddRequestData("vnp_TxnRef", transaction.Id.ToString("N"));

        var paymentUrl = vnpay.CreateRequestUrl(_config.BaseUrl, _config.HashSecret);
        return paymentUrl;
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

        // Amount value usually comes back as string from VNPAY
        string vnpAmountStr = queryDict.GetValueOrDefault("vnp_Amount") ?? "0";

        bool isValidSignature = vnpay.ValidateSignature(vnp_SecureHash, _config.HashSecret);
        if (!isValidSignature)
        {
            _logger.LogWarning("VnPay IPN Invalid Signature. TxnRef: {TxnRef}", vnp_TxnRef);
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

        // Check sum amount if needed. We don't have partial payments here.
        long vnp_Amount = Convert.ToInt64(vnpAmountStr);
        long expectedAmount = (long)(transaction.Amount * 100);
        if (vnp_Amount != expectedAmount)
        {
            return new VnPayIpnResponse("04", "Invalid amount");
        }

        if (transaction.Status != PaymentStatus.PENDING)
        {
            return new VnPayIpnResponse("02", "Order already confirmed");
        }

        transaction.ProviderTransactionId = vnp_TransactionNo;

        if (vnp_ResponseCode == "00" && vnp_TransactionStatus == "00")
        {
            transaction.Status = PaymentStatus.SUCCESS;

            if (transaction.Type == PaymentType.TOPUP)
            {
                var wallet = await _walletRepo.GetOrCreateByUserIdAsync(transaction.UserId, ct);
                wallet.Balance += transaction.Amount;

                var wt = new WalletTransaction
                {
                    WalletId = wallet.Id,
                    Amount = transaction.Amount,
                    TxType = WalletTxType.TOPUP,
                    ReferenceId = "VNPAY-" + transaction.Id.ToString("N"),
                    Description = "Nạp qua VNPay TxnId:" + vnp_TransactionNo
                };
                await _walletRepo.AddTransactionAsync(wt, ct);
                
                // Send push
                _ = _notifications.SendPushNotificationAsync(
                    transaction.UserId, 
                    "Nạp tiền thành công", 
                    $"Bạn đã nạp thành công {transaction.Amount:N0} VND vào ví qua VNPAY.", 
                    Backend.Domain.Enums.NotificationType.PAYMENT, 
                    null);
            }
            else if (transaction.Type == PaymentType.INVOICE_PAYMENT && transaction.TargetId.HasValue)
            {
                var invoice = await _invoiceRepo.FindByIdAsync(transaction.TargetId.Value, ct);
                if (invoice != null && invoice.Status != InvoiceStatus.PAID)
                {
                    invoice.Status = InvoiceStatus.PAID;
                    invoice.PaidAt = DateTime.UtcNow;

                    var session = await _sessionRepo.FindByIdAsync(invoice.SessionId, ct);
                    if (session != null && session.State == SessionState.BILLED)
                    {
                        // Update session state logic here if needed.
                    }

                    // Send push
                    _ = _notifications.SendPushNotificationAsync(
                        transaction.UserId, 
                        "Thanh toán hóa đơn thành công", 
                        $"Bạn đã thanh toán thành công {transaction.Amount:N0} VND cho hóa đơn sạc điện qua VNPAY.", 
                        Backend.Domain.Enums.NotificationType.PAYMENT, 
                        null);
                }
            }
        }
        else
        {
            transaction.Status = PaymentStatus.FAILED;
        }

        await _paymentRepo.SaveChangesAsync(ct);
        await _walletRepo.SaveChangesAsync(ct);

        return new VnPayIpnResponse("00", "Confirm Success");
    }
}
