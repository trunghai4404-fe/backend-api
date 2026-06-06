using Backend.Application.DTOs.Bookings;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Services;

public class BookingService
{
    private const decimal BookingDepositAmount = 30_000m;
    private const double MinutesPerKm = 10.0;
    private const int MinTimeoutMinutes = 5;
    private const int MaxTimeoutMinutes = 60;

    private readonly IBookingRepository _bookingRepo;
    private readonly IChargerRepository _chargerRepo;
    private readonly IWalletRepository _walletRepo;
    private readonly IUnitOfWork _uow;
    private readonly ChargerQrTokenService _qrTokenService;
    private readonly LoyaltyService _loyalty;
    private readonly ChargingStartGuardService _startGuard;
    private readonly NotificationService _notificationService;

    public BookingService(
        IBookingRepository bookingRepo,
        IChargerRepository chargerRepo,
        IWalletRepository walletRepo,
        IUnitOfWork uow,
        ChargerQrTokenService qrTokenService,
        LoyaltyService loyalty,
        ChargingStartGuardService startGuard,
        NotificationService notificationService)
    {
        _bookingRepo = bookingRepo;
        _chargerRepo = chargerRepo;
        _walletRepo = walletRepo;
        _uow = uow;
        _qrTokenService = qrTokenService;
        _loyalty = loyalty;
        _startGuard = startGuard;
        _notificationService = notificationService;
    }

    public async Task<BookingResponse> CreateBookingAsync(
        Guid userId,
        CreateBookingRequest req,
        CancellationToken ct)
    {
        await _startGuard.EnsureCanStartAsync(userId, ct);

        var charger = await _chargerRepo.FindByIdAsync(req.ChargerId, ct)
            ?? throw new InvalidOperationException("Trụ sạc không tồn tại.");

        if (charger.Status != ChargerStatus.AVAILABLE)
            throw new InvalidOperationException($"Trụ sạc đang ở trạng thái '{charger.Status}', không thể đặt chỗ.");

        var existingBooking = await _bookingRepo.GetActiveBookingForChargerAsync(req.ChargerId, ct);
        if (existingBooking != null)
            throw new InvalidOperationException("Trụ sạc này đã được đặt trước bởi người dùng khác.");

        var userActiveBooking = await _bookingRepo.GetActiveBookingForUserAsync(userId, ct);
        if (userActiveBooking != null)
            throw new InvalidOperationException("Bạn đang có một lịch đặt chỗ đang chờ. Vui lòng hủy trước khi đặt mới.");

        if (!charger.Station.Lat.HasValue || !charger.Station.Lng.HasValue)
            throw new InvalidOperationException("Trạm sạc chưa có thông tin tọa độ GPS.");

        double distanceKm = CalculateDistanceKm(
            req.UserLat, req.UserLng,
            (double)charger.Station.Lat.Value, (double)charger.Station.Lng.Value);

        decimal bookingFee = await _loyalty.ApplyBookingMembershipDiscountAsync(userId, BookingDepositAmount, ct);

        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(userId, ct);
        if (wallet.Balance < bookingFee)
            throw new InvalidOperationException($"Số dư ví không đủ. Cần {bookingFee:N0} VND tiền cọc đặt chỗ.");

        double timeoutMinutes = Math.Clamp(distanceKm * MinutesPerKm, MinTimeoutMinutes, MaxTimeoutMinutes);
        var now = DateTime.UtcNow;
        var expiryTime = now.AddMinutes(timeoutMinutes);
        string bookingCode = "BK-" + Guid.NewGuid().ToString("N")[..8].ToUpper();

        wallet.Balance -= bookingFee;
        await _walletRepo.AddTransactionAsync(new WalletTransaction
        {
            Id = Guid.NewGuid(),
            WalletId = wallet.Id,
            Amount = -bookingFee,
            TxType = WalletTxType.BOOKING_FEE,
            ReferenceId = bookingCode,
            Description = $"Tiền cọc booking trụ {charger.ChargerCode}"
        }, ct);

        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ChargerId = req.ChargerId,
            StartTime = now,
            ExpiryTime = expiryTime,
            BookingFee = bookingFee,
            DistanceKm = distanceKm,
            Status = BookingStatus.Pending,
            BookingCode = bookingCode
        };

        await _bookingRepo.AddAsync(booking, ct);
        charger.Status = ChargerStatus.RESERVED;

        await _uow.SaveChangesAsync(ct);

        return MapToResponse(booking, charger);
    }

    public async Task CancelBookingAsync(Guid userId, Guid bookingId, CancellationToken ct)
    {
        var booking = await _bookingRepo.FindByIdAsync(bookingId, ct)
            ?? throw new InvalidOperationException("Booking không tồn tại.");

        if (booking.UserId != userId)
            throw new UnauthorizedAccessException("Bạn không có quyền hủy booking này.");

        if (booking.Status != BookingStatus.Pending)
            throw new InvalidOperationException("Chỉ có thể hủy booking đang ở trạng thái Pending.");

        booking.Status = BookingStatus.Cancelled;

        var charger = await _chargerRepo.FindByIdAsync(booking.ChargerId, ct);
        if (charger != null && charger.Status == ChargerStatus.RESERVED)
            charger.Status = ChargerStatus.AVAILABLE;

        await _uow.SaveChangesAsync(ct);
    }

    public async Task HandleExpiredBookingAsync(Booking booking, CancellationToken ct)
    {
        if (booking.Status != BookingStatus.Pending) return;

        booking.Status = BookingStatus.Cancelled;

        var charger = await _chargerRepo.FindByIdAsync(booking.ChargerId, ct);
        if (charger != null && charger.Status == ChargerStatus.RESERVED)
            charger.Status = ChargerStatus.AVAILABLE;

        await _uow.SaveChangesAsync(ct);

        // Thông báo đẩy: booking hết hạn do người dùng không đến quét QR
        await _notificationService.SendPushNotificationAsync(
            booking.UserId,
            title: "Booking đã hết hạn",
            body: $"Bạn đã không đến quét QR trong thời gian cho phép. " +
                  $"Booking {booking.BookingCode}{(charger != null ? $" tại trụ {charger.ChargerCode}" : "")} đã bị hủy tự động. " +
                  "Tiền cọc không được hoàn do bạn không đến đúng giờ.",
            type: Backend.Domain.Enums.NotificationType.BOOKING,
            data: System.Text.Json.JsonSerializer.Serialize(new
            {
                bookingId = booking.Id,
                bookingCode = booking.BookingCode,
                reason = "EXPIRED"
            }));
    }

    /// <summary>
    /// Hủy booking và hoàn tiền cọc khi charger chuyển sang FAULT hoặc MAINTENANCE.
    /// Gửi thông báo đẩy với nội dung phù hợp theo lý do.
    /// </summary>
    public async Task HandleChargerFaultAsync(Guid chargerId, ChargerStatus chargerStatus, CancellationToken ct)
    {
        var booking = await _bookingRepo.GetRefundableBookingForChargerAsync(chargerId, ct);
        if (booking == null) return;

        var charger = await _chargerRepo.FindByIdAsync(chargerId, ct);
        var chargerCode = charger?.ChargerCode ?? chargerId.ToString()[..8];

        booking.Status = BookingStatus.Cancelled;

        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(booking.UserId, ct);
        wallet.Balance += booking.BookingFee;
        await _walletRepo.AddTransactionAsync(new WalletTransaction
        {
            Id = Guid.NewGuid(),
            WalletId = wallet.Id,
            Amount = booking.BookingFee,
            TxType = WalletTxType.REFUND,
            ReferenceId = booking.BookingCode,
            Description = chargerStatus == ChargerStatus.MAINTENANCE
                ? $"Hoàn tiền cọc booking: trụ {chargerCode} đang bảo trì (Booking {booking.BookingCode})"
                : $"Hoàn tiền cọc booking: trụ {chargerCode} gặp sự cố (Booking {booking.BookingCode})"
        }, ct);

        await _uow.SaveChangesAsync(ct);

        // Thông báo đẩy: hủy booking + hoàn tiền do trụ không khả dụng
        var (title, body) = chargerStatus == ChargerStatus.MAINTENANCE
            ? ("Booking đã bị hủy",
               $"Trụ sạc {chargerCode} đang được bảo trì. " +
               $"Booking {booking.BookingCode} đã bị hủy tự động và tiền cọc " +
               $"{booking.BookingFee:N0} VND đã được hoàn vào ví.")
            : ("Booking đã bị hủy",
               $"Trụ sạc {chargerCode} gặp sự cố. " +
               $"Booking {booking.BookingCode} đã bị hủy tự động và tiền cọc " +
               $"{booking.BookingFee:N0} VND đã được hoàn vào ví.");

        await _notificationService.SendPushNotificationAsync(
            booking.UserId,
            title: title,
            body: body,
            type: Backend.Domain.Enums.NotificationType.BOOKING,
            data: System.Text.Json.JsonSerializer.Serialize(new
            {
                bookingId = booking.Id,
                bookingCode = booking.BookingCode,
                refundAmount = booking.BookingFee,
                reason = chargerStatus == ChargerStatus.MAINTENANCE ? "CHARGER_MAINTENANCE" : "CHARGER_FAULT"
            }));
    }

    public async Task<QrScanResponse> ScanQrAsync(Guid userId, QrScanRequest req, CancellationToken ct)
    {
        var startGuardResult = await _startGuard.CheckAsync(userId, ct);
        if (startGuardResult.IsBlocked)
        {
            await _startGuard.NotifyBlockedAsync(userId, startGuardResult, ct);
            return new QrScanResponse("ERROR", startGuardResult.Message, null);
        }

        var qrResult = _qrTokenService.Validate(req.QrCodeData);
        if (!qrResult.IsValid || string.IsNullOrWhiteSpace(qrResult.ChargerCode))
            return new QrScanResponse("ERROR", qrResult.ErrorMessage ?? "Mã QR không hợp lệ hoặc đã hết hạn. Vui lòng quét lại.", null);

        var charger = await _chargerRepo.FindByCodeAsync(qrResult.ChargerCode, ct);
        if (charger == null)
            return new QrScanResponse("ERROR", "Trụ sạc không tồn tại.", null);

        if (charger.Status == ChargerStatus.OCCUPIED)
            return new QrScanResponse("ERROR", "Trụ sạc đang được sử dụng bởi người khác.", null);

        if (charger.Status is ChargerStatus.FAULT or ChargerStatus.OFFLINE or ChargerStatus.MAINTENANCE)
            return new QrScanResponse("ERROR", $"Trụ sạc hiện không khả dụng (trạng thái: {charger.Status}).", null);

        if (!charger.Station.Lat.HasValue || !charger.Station.Lng.HasValue)
            return new QrScanResponse("ERROR", "Trạm sạc chưa có thông tin tọa độ GPS.", null);

        double distanceM = CalculateDistanceKm(
            req.UserLat, req.UserLng,
            (double)charger.Station.Lat.Value, (double)charger.Station.Lng.Value) * 1000.0;

        if (distanceM > 200)
            return new QrScanResponse("ERROR", $"Bạn đang cách trụ sạc khoảng {distanceM:F0}m. Vui lòng đến gần hơn để sạc.", null);

        var booking = await _bookingRepo.GetActiveBookingForChargerAsync(charger.Id, ct);

        if (booking != null)
        {
            if (booking.UserId != userId)
                return new QrScanResponse("ERROR", "Trụ sạc này đã được đặt trước bởi người dùng khác. Vui lòng chọn trụ khác.", null);

            booking.Status = BookingStatus.Active;
            await _uow.SaveChangesAsync(ct);

            return new QrScanResponse("SUCCESS", "Xác nhận thành công. Đây là phiên sạc đã đặt trước.", new QrScanData(
                IsReserved: true,
                BookingId: booking.BookingCode,
                ChargerId: charger.Id,
                ChargerCode: charger.ChargerCode,
                Config: new QrScanConfig(
                    PricePerKwh: charger.PricePerKwh,
                    MaxPower: charger.MaxPowerW,
                    SuggestedTarget: null
                )
            ));
        }

        if (charger.Status != ChargerStatus.AVAILABLE)
            return new QrScanResponse("ERROR", $"Trụ sạc không ở trạng thái sẵn sàng (trạng thái: {charger.Status}).", null);

        return new QrScanResponse("SUCCESS", "Xác nhận thành công. Chào mừng bạn đến sạc!", new QrScanData(
            IsReserved: false,
            BookingId: null,
            ChargerId: charger.Id,
            ChargerCode: charger.ChargerCode,
            Config: new QrScanConfig(
                PricePerKwh: charger.PricePerKwh,
                MaxPower: charger.MaxPowerW,
                SuggestedTarget: null
            )
        ));
    }

    public async Task<BookingResponse?> GetMyActiveBookingAsync(Guid userId, CancellationToken ct)
    {
        var booking = await _bookingRepo.GetActiveBookingForUserAsync(userId, ct);
        if (booking == null) return null;

        var charger = await _chargerRepo.FindByIdAsync(booking.ChargerId, ct);
        return MapToResponse(booking, charger!);
    }

    private static double CalculateDistanceKm(double lat1, double lng1, double lat2, double lng2)
    {
        const double R = 6371.0;
        double dLat = ToRad(lat2 - lat1);
        double dLng = ToRad(lng2 - lng1);
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                 + Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2))
                 * Math.Sin(dLng / 2) * Math.Sin(dLng / 2);
        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRad(double deg) => deg * Math.PI / 180.0;

    private static BookingResponse MapToResponse(Booking b, Charger c) => new(
        b.Id,
        b.BookingCode,
        b.ChargerId,
        c.ChargerCode,
        c.DisplayName,
        b.Status,
        b.StartTime,
        b.ExpiryTime,
        b.BookingFee,
        b.DistanceKm,
        b.CreatedAt
    );
}
