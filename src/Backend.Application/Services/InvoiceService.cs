using Backend.Application.DTOs.Invoice;
using Backend.Application.DTOs.Loyalty;
using Backend.Application.DTOs.Payment;
using Backend.Application.DTOs.Users;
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
    private readonly IChargerRepository _chargerRepo;
    private readonly IStationRepository _stationRepo;
    private readonly IBookingRepository _bookingRepo;
    private readonly LoyaltyService _loyalty;

    public InvoiceService(
        IInvoiceRepository invoiceRepo,
        IWalletRepository walletRepo,
        IChargingSessionRepository sessionRepo,
        IVnPayService vnPayService,
        IPaymentTransactionRepository paymentRepo,
        IUserRepository userRepo,
        IChargerRepository chargerRepo,
        IStationRepository stationRepo,
        IBookingRepository bookingRepo,
        LoyaltyService loyalty)
    {
        _invoiceRepo = invoiceRepo;
        _walletRepo = walletRepo;
        _sessionRepo = sessionRepo;
        _vnPayService = vnPayService;
        _paymentRepo = paymentRepo;
        _userRepo = userRepo;
        _chargerRepo = chargerRepo;
        _stationRepo = stationRepo;
        _bookingRepo = bookingRepo;
        _loyalty = loyalty;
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

    public async Task<PaymentResponse> PayInvoiceVnPayAsync(Guid userId, Guid invoiceId, PayInvoiceRequest? request, string clientIpAddress, CancellationToken ct)
    {
        var invoice = await _invoiceRepo.FindByIdAsync(invoiceId, ct)
            ?? throw new InvalidOperationException("Hóa đơn không tồn tại.");

        if (invoice.UserId != userId)
            throw new UnauthorizedAccessException("Bạn không có quyền thanh toán hóa đơn này.");

        if (invoice.Status == InvoiceStatus.PAID)
            throw new InvalidOperationException("Hóa đơn này đã được thanh toán.");

        await _loyalty.PrepareInvoiceVoucherAsync(userId, invoice, ToApplyVoucherRequest(request), ct);

        if (invoice.Amount == 0m)
        {
            invoice.Status = InvoiceStatus.PAID;
            invoice.PaidAt = DateTime.UtcNow;
            await _loyalty.MarkInvoiceVoucherUsedAsync(invoice, ct);

            var zeroSession = await _sessionRepo.FindByIdAsync(invoice.SessionId, ct);
            if (zeroSession != null && zeroSession.State == SessionState.BILLED)
            {
                zeroSession.State = SessionState.COMPLETE;
            }

            await _invoiceRepo.SaveChangesAsync(ct);
            await _loyalty.AwardPointsForPaidInvoiceAsync(invoice, ct);

            return new PaymentResponse(
                Success: true,
                Message: "Hóa đơn đã được thanh toán bằng voucher.",
                PaymentUrl: string.Empty,
                TransactionId: Guid.Empty
            );
        }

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

        return new PaymentResponse(
            Success: true,
            Message: "Tạo link thanh toán hóa đơn VNPay thành công",
            PaymentUrl: paymentUrl,
            TransactionId: transaction.Id
        );
    }

    public async Task<InvoiceResponse> PayInvoiceAsync(Guid userId, Guid invoiceId, PayInvoiceRequest? request, CancellationToken ct)
    {
        var invoice = await _invoiceRepo.FindByIdAsync(invoiceId, ct)
            ?? throw new InvalidOperationException("Hóa đơn không tồn tại.");

        if (invoice.UserId != userId)
            throw new UnauthorizedAccessException("Bạn không có quyền thanh toán hóa đơn này.");

        if (invoice.Status == InvoiceStatus.PAID)
            throw new InvalidOperationException("Hóa đơn này đã được thanh toán.");

        await _loyalty.PrepareInvoiceVoucherAsync(userId, invoice, ToApplyVoucherRequest(request), ct);

        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(userId, ct);

        if (wallet.Balance < invoice.Amount)
            throw new InvalidOperationException("Số dư ví không đủ để thanh toán hóa đơn.");

        wallet.Balance -= invoice.Amount;

        invoice.Status = InvoiceStatus.PAID;
        invoice.PaidAt = DateTime.UtcNow;
        await _loyalty.MarkInvoiceVoucherUsedAsync(invoice, ct);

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
        await _loyalty.AwardPointsForPaidInvoiceAsync(invoice, ct);

        return await MapToResponseAsync(invoice, ct);
    }

    public async Task<VoucherPreviewResponse> PreviewVoucherAsync(Guid userId, Guid invoiceId, ApplyVoucherRequest request, CancellationToken ct)
        => await _loyalty.PreviewVoucherAsync(userId, invoiceId, request, ct);

    private async Task<InvoiceResponse> MapToResponseAsync(Domain.Entities.Invoice invoice, CancellationToken ct)
    {
        var user = await _userRepo.FindByIdAsync(invoice.UserId, ct);
        var userDto = user != null ? new UserMeResponse(
            user.Id,
            user.Phone,
            user.Email,
            user.FullName,
            user.AvatarUrl,
            user.IsVerified,
            user.IsActive,
            await _userRepo.GetUserRolesAsync(user.Id, ct),
            null
        ) : throw new InvalidOperationException("User không tồn tại.");

        return new InvoiceResponse(
            invoice.Id,
            invoice.SessionId,
            userDto,
            invoice.OriginalAmount,
            invoice.DiscountAmount,
            invoice.Amount,
            invoice.Currency,
            invoice.Status,
            invoice.PaidAt,
            invoice.CreatedAt,
            invoice.UpdatedAt
        );
    }

    public async Task<InvoiceDetailResponse> GetInvoiceDetailAsync(Guid invoiceId, CancellationToken ct)
    {
        var invoice = await _invoiceRepo.FindByIdAsync(invoiceId, ct)
            ?? throw new InvalidOperationException("Hóa đơn không tồn tại.");

        var session = await _sessionRepo.FindByIdAsync(invoice.SessionId, ct)
            ?? throw new InvalidOperationException("Phiên sạc không tồn tại.");

        var charger = await _chargerRepo.FindByIdAsync(session.ChargerId, ct)
            ?? throw new InvalidOperationException("Trụ sạc không tồn tại.");

        var station = await _stationRepo.FindByIdAsync(charger.StationId, ct)
            ?? throw new InvalidOperationException("Trạm sạc không tồn tại.");

        var user = await _userRepo.FindByIdAsync(invoice.UserId, ct)
            ?? throw new InvalidOperationException("Người dùng không tồn tại.");

        var gatewayPayment = await _paymentRepo.FindByInvoiceIdAsync(invoice.Id, ct);
        var walletPayment = await _walletRepo.FindInvoicePaymentTransactionAsync(invoice.UserId, invoice.Id, ct);
        var booking = await _bookingRepo.FindRelevantForSessionAsync(
            invoice.UserId,
            session.ChargerId,
            session.StartAt,
            session.EndAt,
            ct);

        TimeSpan? duration = null;
        if (session.EndAt.HasValue && session.StartAt.HasValue)
        {
            duration = session.EndAt.Value - session.StartAt.Value;
        }

        var userDetail = new UserDetailForInvoice(
            user.Id,
            user.FullName,
            user.Email,
            user.Phone,
            user.IsVerified,
            user.IsActive,
            user.LastLoginAt,
            user.VehicleModelId
        );

        var stationDetail = new StationDetailForInvoice(
            station.Id,
            station.Name,
            station.Address,
            station.Lat,
            station.Lng,
            station.Status,
            station.CreatedAt,
            station.UpdatedAt
        );

        var sessionDetail = new ChargingSessionDetail(
            session.Id,
            session.UserId,
            session.State,
            session.StartAt,
            session.EndAt,
            session.EnergyKwh,
            session.Cost,
            session.Currency,
            session.TargetAmount,
            duration,
            session.CreatedAt,
            session.UpdatedAt,
            charger.Id,
            charger.ChargerCode,
            charger.DisplayName,
            charger.Status,
            charger.MaxPowerW,
            charger.PricePerKwh,
            charger.LastSeenAt,
            stationDetail
        );

        BookingDetailForInvoice? bookingDetail = null;
        if (booking != null)
        {
            bookingDetail = new BookingDetailForInvoice(
                booking.Id,
                booking.BookingCode,
                booking.Status,
                booking.StartTime,
                booking.ExpiryTime,
                booking.BookingFee,
                booking.DistanceKm,
                booking.CreatedAt,
                booking.UpdatedAt
            );
        }

        var paymentDetail = BuildPaymentDetail(invoice, gatewayPayment, walletPayment, bookingDetail);

        return new InvoiceDetailResponse(
            invoice.Id,
            $"INV-{invoice.Id.ToString("N")[..8].ToUpper()}",
            invoice.OriginalAmount,
            invoice.DiscountAmount,
            invoice.Amount,
            invoice.Currency,
            invoice.Status,
            invoice.PaidAt,
            invoice.CreatedAt,
            invoice.UpdatedAt,
            userDetail,
            sessionDetail,
            paymentDetail,
            bookingDetail,
            bookingDetail?.BookingFee ?? 0m,
            bookingDetail?.BookingCode,
            bookingDetail?.DistanceKm
        );
    }

    private static PaymentDetail? BuildPaymentDetail(
        Domain.Entities.Invoice invoice,
        Domain.Entities.PaymentTransaction? gatewayPayment,
        Domain.Entities.WalletTransaction? walletPayment,
        BookingDetailForInvoice? booking)
    {
        if (gatewayPayment != null && (gatewayPayment.Status == PaymentStatus.SUCCESS || walletPayment == null))
        {
            return new PaymentDetail(
                gatewayPayment.Id,
                gatewayPayment.Provider,
                gatewayPayment.Status,
                gatewayPayment.Type,
                gatewayPayment.Amount,
                gatewayPayment.Currency,
                gatewayPayment.ProviderTransactionId,
                gatewayPayment.TargetId?.ToString(),
                gatewayPayment.CreatedAt,
                gatewayPayment.UpdatedAt,
                gatewayPayment.Description ?? string.Empty
            );
        }

        if (walletPayment != null)
        {
            return new PaymentDetail(
                walletPayment.Id,
                "WALLET",
                PaymentStatus.SUCCESS,
                PaymentType.INVOICE_PAYMENT,
                Math.Abs(walletPayment.Amount),
                invoice.Currency,
                null,
                walletPayment.ReferenceId,
                walletPayment.CreatedAt,
                walletPayment.UpdatedAt,
                walletPayment.Description ?? string.Empty
            );
        }

        if (invoice.Status == InvoiceStatus.PAID && invoice.Amount == 0m && booking != null)
        {
            return new PaymentDetail(
                null,
                "BOOKING_FEE",
                PaymentStatus.SUCCESS,
                PaymentType.INVOICE_PAYMENT,
                0m,
                invoice.Currency,
                null,
                booking.BookingCode,
                invoice.PaidAt.HasValue ? ToUtcOffset(invoice.PaidAt.Value) : invoice.UpdatedAt,
                invoice.UpdatedAt,
                "Hoa don duoc tat toan bang phi booking da khau tru."
            );
        }

        if (invoice.Status == InvoiceStatus.UNPAID)
        {
            return new PaymentDetail(
                null,
                "UNPAID",
                PaymentStatus.PENDING,
                PaymentType.INVOICE_PAYMENT,
                invoice.Amount,
                invoice.Currency,
                null,
                null,
                null,
                invoice.UpdatedAt,
                "Hoa don chua duoc thanh toan."
            );
        }

        return null;
    }

    private static DateTimeOffset ToUtcOffset(DateTime value)
    {
        var utcValue = value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);

        return new DateTimeOffset(utcValue);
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

    private static ApplyVoucherRequest? ToApplyVoucherRequest(PayInvoiceRequest? request)
    {
        if (request == null) return null;
        if (!request.UserVoucherId.HasValue && string.IsNullOrWhiteSpace(request.VoucherCode)) return null;
        return new ApplyVoucherRequest(request.UserVoucherId, request.VoucherCode);
    }
}
