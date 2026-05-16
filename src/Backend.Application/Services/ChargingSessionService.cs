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
    private readonly ChargerQrTokenService _qrTokenService;

    public ChargingSessionService(
        IChargingSessionRepository sessions,
        IChargerRepository chargers,
        IInvoiceRepository invoices,
        ICurrentUserService currentUsers,
        IWalletRepository wallets,
        IBookingRepository bookings,
        ChargerQrTokenService qrTokenService)
    {
        _sessions = sessions;
        _chargers = chargers;
        _invoices = invoices;
        _currentUsers = currentUsers;
        _wallets = wallets;
        _bookings = bookings;
        _qrTokenService = qrTokenService;
    }

    public async Task<SessionDetailResponse> CreateAsync(CreateSessionRequest req, CancellationToken ct)
    {
        var userId = _currentUsers.UserId
            ?? throw new UnauthorizedAccessException("Người dùng chưa đăng nhập.");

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

        var session = new ChargingSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ChargerId = charger.Id,
            State = SessionState.CREATED,
            TargetAmount = req.TargetAmount,
            Currency = "VND"
        };

        await _sessions.AddAsync(session, ct);
        await _sessions.SaveChangesAsync(ct);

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

    public async Task<SessionDetailResponse?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var s = await _sessions.FindByIdAsync(id, ct);
        if (s == null) return null;

        var inv = await _invoices.FindBySessionIdAsync(id, ct);
        return ToDetail(s, inv?.Id);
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

    private static SessionDetailResponse ToDetail(ChargingSession s, Guid? invoiceId)
        => new(
            s.Id, s.UserId, s.ChargerId, s.Charger?.DisplayName ?? string.Empty, s.State,
            s.StartAt, s.EndAt,
            s.EnergyKwh, s.Cost,
            s.TargetAmount, s.Currency,
            s.CreatedAt, s.UpdatedAt,
            invoiceId
        );
}
