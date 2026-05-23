using Backend.Application.DTOs.ChargingSessions;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Services;

public class ChargingSessionService
{
    private readonly IChargingSessionRepository _sessions;
    private readonly IChargerRepository _chargers;
    private readonly IInvoiceRepository _invoices;
    private readonly ICurrentUserService _currentUsers;
    private readonly IWalletRepository _wallets;
    private readonly IBookingRepository _bookings;
    private readonly IUserRepository _users;
    private readonly IPaymentTransactionRepository _payments;
    private readonly ChargerQrTokenService _qrTokenService;
    private readonly ChargingStartGuardService _startGuard;
    private readonly PricingService _pricing;

    public ChargingSessionService(
        IChargingSessionRepository sessions,
        IChargerRepository chargers,
        IInvoiceRepository invoices,
        ICurrentUserService currentUsers,
        IWalletRepository wallets,
        IBookingRepository bookings,
        IUserRepository users,
        IPaymentTransactionRepository payments,
        ChargerQrTokenService qrTokenService,
        ChargingStartGuardService startGuard,
        PricingService pricing)
    {
        _sessions = sessions;
        _chargers = chargers;
        _invoices = invoices;
        _currentUsers = currentUsers;
        _wallets = wallets;
        _bookings = bookings;
        _users = users;
        _payments = payments;
        _qrTokenService = qrTokenService;
        _startGuard = startGuard;
        _pricing = pricing;
    }

    public async Task<SessionDetailResponse> CreateAsync(CreateSessionRequest req, CancellationToken ct)
    {
        var userId = _currentUsers.UserId
            ?? throw new UnauthorizedAccessException("Người dùng chưa đăng nhập.");

        await _startGuard.EnsureCanStartAsync(userId, ct);

        var charger = await _chargers.FindByIdAsync(req.ChargerId, ct)
            ?? throw new InvalidOperationException("Charger không tồn tại.");

        // If the current user has an active/pending booking for this charger, prefer it
        // and allow starting the session without requiring a QR code.
        var booking = await _bookings.GetActiveBookingForUserAndChargerAsync(userId, charger.Id, ct);
        if (booking != null)
        {
            if (booking.Status != BookingStatus.Active)
                throw new InvalidOperationException("Vui lòng quét mã QR tại trụ sạc trước khi bắt đầu phiên sạc đã đặt.");
            // User has an active booking for this charger, allow start.
        }
        else
        {
            if (charger.Status == ChargerStatus.RESERVED)
            {
                throw new InvalidOperationException("Trụ sạc đang được giữ chỗ cho người dùng khác.");
            }

            if (charger.Status != ChargerStatus.AVAILABLE)
            {
                throw new InvalidOperationException("Charger không sẵn sàng.");
            }

            // If client didn't send a QR and charger is AVAILABLE, allow starting without QR.
            if (!string.IsNullOrWhiteSpace(req.QrCodeData))
            {
                var qrResult = _qrTokenService.Validate(req.QrCodeData);
                if (!qrResult.IsValid)
                    throw new InvalidOperationException(qrResult.ErrorMessage ?? "Mã QR không hợp lệ hoặc đã hết hạn.");

                if (!string.Equals(qrResult.ChargerCode, charger.ChargerCode, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Mã QR không thuộc trụ sạc đang được chọn.");
            }
        }

        if (req.TargetAmount != 0 && req.TargetAmount < 100000)
            throw new InvalidOperationException("Số tiền thiết lập cho lượt sạc tối thiểu là 100.000 VND");

        var wallet = await _wallets.GetOrCreateByUserIdAsync(userId, ct);

        if (req.TargetAmount.HasValue && req.TargetAmount.Value != 0 && wallet.Balance < req.TargetAmount.Value)
            throw new InvalidOperationException("Số dư ví không đủ để bắt đầu lượt sạc với số tiền yêu cầu.");

        var pricing = await _pricing.CalculatePriceAsync(charger.Id, userId, DateTimeOffset.UtcNow, ct);

        var session = new ChargingSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ChargerId = charger.Id,
            State = SessionState.CREATED,
            TargetAmount = req.TargetAmount,
            Currency = "VND",
            AppliedPricePerKwh = pricing.FinalPricePerKwh,
            PricingSnapshotJson = pricing.PricingSnapshotJson
        };

        await _sessions.AddAsync(session, ct);
        await _sessions.SaveChangesAsync(ct);
        if (pricing.LogId.HasValue)
        {
            await _pricing.AttachCalculationLogToSessionAsync(pricing.LogId.Value, session.Id, ct);
        }

        return ToDetail(session, invoiceId: null);
    }

    public async Task<PagedResult<SessionListItem>> ListAsync(
        Guid? userId,
        Guid? chargerId,
        SessionState? state,
        DateTime? from,
        DateTime? to,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var (sessions, total) = await _sessions.SearchAsync(userId, chargerId, state, from, to, page, pageSize, ct);
        var items = sessions.Select(x => new SessionListItem(
            x.Id,
            x.ChargerId,
            x.Charger?.DisplayName ?? string.Empty,
            x.State,
            x.StartAt,
            x.EndAt,
            x.EnergyKwh,
            x.Cost,
            x.CreatedAt,
            x.UpdatedAt
        )).ToList();
        return new PagedResult<SessionListItem>(page, pageSize, total, items);
    }

    /// <summary>
    /// Trả về danh sách phiên sạc thuộc về user hiện tại (End-User endpoint).
    /// userId được enforce từ JWT — user chỉ thấy session của chính mình.
    /// </summary>
    public async Task<SessionListWithTotalsResponse> ListMySessionsAsync(
        Guid userId,
        SessionState? state,
        DateTime? from,
        DateTime? to,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var (sessions, total) = await _sessions.SearchAsync(userId, chargerId: null, state, from, to, page, pageSize, ct);
        var (totalEnergyKwh, totalPaidAmount) = await _sessions.GetTotalsAsync(userId, chargerId: null, state, from, to, ct);

        var items = sessions.Select(x => new SessionListItem(
            x.Id,
            x.ChargerId,
            x.Charger?.DisplayName ?? string.Empty,
            x.State,
            x.StartAt,
            x.EndAt,
            x.EnergyKwh,
            x.Cost,
            x.CreatedAt,
            x.UpdatedAt
        )).ToList();

        return new SessionListWithTotalsResponse(page, pageSize, total, totalEnergyKwh, totalPaidAmount, items);
    }

    public async Task<ChargingSessionDetailResponse?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var session = await _sessions.FindByIdAsync(id, ct);
        if (session == null) return null;

        var user = await _users.FindByIdAsync(session.UserId, ct)
            ?? throw new InvalidOperationException("Người dùng không tồn tại.");

        var charger = session.Charger ?? await _chargers.FindByIdAsync(session.ChargerId, ct)
            ?? throw new InvalidOperationException("Trụ sạc không tồn tại.");

        if (charger.Station == null)
        {
            charger = await _chargers.FindByIdAsync(session.ChargerId, ct)
                ?? throw new InvalidOperationException("Trụ sạc không tồn tại.");
        }

        var invoice = await _invoices.FindBySessionIdAsync(id, ct);
        var gatewayPayment = invoice == null ? null : await _payments.FindByInvoiceIdAsync(invoice.Id, ct);
        var walletPayment = invoice == null ? null : await _wallets.FindInvoicePaymentTransactionAsync(session.UserId, invoice.Id, ct);
        var booking = await _bookings.FindRelevantForSessionAsync(
            session.UserId,
            session.ChargerId,
            session.StartAt,
            session.EndAt,
            ct);

        return await ToDetailedResponseAsync(session, user, charger, invoice, gatewayPayment, walletPayment, booking, ct);
    }

    public async Task<SessionPricingResponse?> GetPricingAsync(Guid id, CancellationToken ct)
    {
        var session = await _sessions.FindByIdAsync(id, ct);
        return session == null
            ? null
            : new SessionPricingResponse(session.Id, session.AppliedPricePerKwh, session.PricingSnapshotJson);
    }

    public async Task<SessionStateSummary> GetStateSummaryAsync(CancellationToken ct)
    {
        var summary = await _sessions.GetStateSummaryAsync(ct);
        return new SessionStateSummary(
            summary.GetValueOrDefault(SessionState.CREATED),
            summary.GetValueOrDefault(SessionState.RUNNING),
            summary.GetValueOrDefault(SessionState.PAUSED),
            summary.GetValueOrDefault(SessionState.STOPPED),
            summary.GetValueOrDefault(SessionState.BILLED),
            summary.GetValueOrDefault(SessionState.COMPLETE),
            summary.GetValueOrDefault(SessionState.FAILED),
            summary.GetValueOrDefault(SessionState.CANCALLED)
        );
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var session = await _sessions.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Phiên sạc không tồn tại.");

        if (session.State == SessionState.RUNNING || session.State == SessionState.PAUSED)
            throw new InvalidOperationException("Không thể xóa phiên sạc đang hoạt động.");

        await _sessions.DeleteAsync(id, ct);
    }

    private async Task<ChargingSessionDetailResponse> ToDetailedResponseAsync(
        ChargingSession session,
        User user,
        Charger charger,
        Invoice? invoice,
        PaymentTransaction? gatewayPayment,
        WalletTransaction? walletPayment,
        Booking? booking,
        CancellationToken ct)
    {
        var roles = await _users.GetUserRolesAsync(user.Id, ct);
        var station = charger.Station;

        var userDetail = new SessionUserDetail(
            user.Id,
            user.FullName,
            user.Email,
            user.Phone,
            user.IsVerified,
            user.IsActive,
            user.LastLoginAt,
            user.VehicleModelId,
            roles
        );

        var stationDetail = station == null
            ? null
            : new SessionStationDetail(
                station.Id,
                station.Name,
                station.Address,
                station.Lat,
                station.Lng,
                station.Status,
                station.CreatedAt,
                station.UpdatedAt
            );

        var chargerDetail = new SessionChargerDetail(
            charger.Id,
            charger.StationId,
            charger.ChargerCode,
            charger.DisplayName,
            charger.Status,
            charger.MaxPowerW,
            charger.PricePerKwh,
            charger.LastSeenAt,
            charger.CreatedAt,
            charger.UpdatedAt,
            stationDetail
        );

        var invoiceDetail = invoice == null
            ? null
            : new SessionInvoiceDetail(
                invoice.Id,
                invoice.Amount,
                invoice.Currency,
                invoice.Status,
                invoice.PaidAt,
                invoice.CreatedAt,
                invoice.UpdatedAt
            );

        var bookingDetail = booking == null
            ? null
            : new SessionBookingDetail(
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

        return new ChargingSessionDetailResponse(
            session.Id,
            session.State,
            session.StartAt,
            session.EndAt,
            GetDuration(session),
            session.EnergyKwh,
            session.Cost,
            session.TargetAmount,
            session.Currency,
            session.AppliedPricePerKwh,
            session.PricingSnapshotJson,
            session.CreatedAt,
            session.UpdatedAt,
            userDetail,
            chargerDetail,
            invoiceDetail,
            BuildPaymentDetail(invoice, gatewayPayment, walletPayment, bookingDetail),
            bookingDetail
        );
    }

    private static TimeSpan? GetDuration(ChargingSession session)
    {
        return session.StartAt.HasValue && session.EndAt.HasValue
            ? session.EndAt.Value - session.StartAt.Value
            : null;
    }

    private static SessionPaymentDetail? BuildPaymentDetail(
        Invoice? invoice,
        PaymentTransaction? gatewayPayment,
        WalletTransaction? walletPayment,
        SessionBookingDetail? booking)
    {
        if (gatewayPayment != null && (gatewayPayment.Status == PaymentStatus.SUCCESS || walletPayment == null))
        {
            return new SessionPaymentDetail(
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

        if (invoice == null)
        {
            return null;
        }

        if (walletPayment != null)
        {
            return new SessionPaymentDetail(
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
            return new SessionPaymentDetail(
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
                "Hóa đơn đã được thanh toán bằng phí đặt chỗ."
            );
        }

        if (invoice.Status == InvoiceStatus.UNPAID)
        {
            return new SessionPaymentDetail(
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
                "Hóa đơn chưa được thanh toán."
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

    private static SessionDetailResponse ToDetail(ChargingSession s, Guid? invoiceId)
        => new(
            s.Id, s.UserId, s.ChargerId, s.Charger?.DisplayName ?? string.Empty, s.State,
            s.StartAt, s.EndAt,
            s.EnergyKwh, s.Cost,
            s.TargetAmount, s.Currency,
            s.AppliedPricePerKwh, s.PricingSnapshotJson,
            s.CreatedAt, s.UpdatedAt,
            invoiceId
        );
}
