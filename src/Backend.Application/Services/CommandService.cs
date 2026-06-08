using Backend.Application.DTOs.Command;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using System.Text.Json;

namespace Backend.Application.Services;

public class CommandService
{
    private readonly IUnitOfWork _uow;
    private readonly IChargingSessionRepository _sessions;
    private readonly IChargerCommandRepository _commands;
    private readonly IChargerRepository _chargers;
    private readonly IInvoiceRepository _invoices;
    private readonly IBookingRepository _bookings;
    private readonly IMqttPublisher _mqttPublisher;
    private readonly IRealtimeNotifier _notifier;
    private readonly LoyaltyService _loyalty;
    private readonly ChargingStartGuardService _startGuard;
    private readonly PricingService _pricing;
    private readonly NotificationService _notifications;

    public CommandService(
        IUnitOfWork uow,
        IChargingSessionRepository sessions,
        IChargerCommandRepository commands,
        IChargerRepository chargers,
        IInvoiceRepository invoices,
        IBookingRepository bookings,
        IMqttPublisher mqttPublisher,
        IRealtimeNotifier notifier,
        LoyaltyService loyalty,
        ChargingStartGuardService startGuard,
        PricingService pricing,
        NotificationService notifications)
    {
        _uow = uow;
        _sessions = sessions;
        _commands = commands;
        _chargers = chargers;
        _invoices = invoices;
        _bookings = bookings;
        _mqttPublisher = mqttPublisher;
        _notifier = notifier;
        _loyalty = loyalty;
        _startGuard = startGuard;
        _pricing = pricing;
        _notifications = notifications;
    }

    public async Task<CommandResponse> QueueAsync(Guid sessionId, CommandType type, CancellationToken ct)
    {
        var session = await _sessions.FindByIdAsync(sessionId, ct)
            ?? throw new InvalidOperationException("Session không tồn tại.");

        var charger = await _chargers.FindByIdAsync(session.ChargerId, ct)
            ?? throw new InvalidOperationException("Charger không tồn tại.");

        if (type == CommandType.START)
            await _startGuard.EnsureCanStartAsync(session.UserId, ct, session.Id);

        if (type == CommandType.START && session.State != SessionState.CREATED && session.State != SessionState.PAUSED)
            throw new InvalidOperationException("Không thể START ở trạng thái hiện tại.");

        if (type == CommandType.START && session.State == SessionState.CREATED)
        {
            var pricing = await _pricing.CalculatePriceAsync(session.ChargerId, session.UserId, DateTimeOffset.UtcNow, ct);
            session.AppliedPricePerKwh = pricing.FinalPricePerKwh;
            session.PricingSnapshotJson = pricing.PricingSnapshotJson;
            if (pricing.LogId.HasValue)
            {
                await _pricing.AttachCalculationLogToSessionAsync(pricing.LogId.Value, session.Id, ct);
            }
        }

        if (type == CommandType.PAUSE && session.State != SessionState.RUNNING)
            throw new InvalidOperationException("Chỉ PAUSE khi đang RUNNING.");

        if (type == CommandType.RESUME && session.State != SessionState.PAUSED)
            throw new InvalidOperationException("Chỉ RESUME khi đang PAUSED.");

        if (type == CommandType.STOP && session.State != SessionState.RUNNING && session.State != SessionState.PAUSED)
            throw new InvalidOperationException("Chỉ STOP khi RUNNING/PAUSED.");

        var activeCommand = await _commands.FindActiveBySessionAndTypeAsync(session.Id, type, ct);
        if (activeCommand != null)
        {
            return new CommandResponse(
                activeCommand.Id,
                activeCommand.ChargerId,
                activeCommand.SessionId,
                activeCommand.Type,
                activeCommand.Status,
                activeCommand.RequestedAt,
                activeCommand.AckedAt,
                activeCommand.FailedAt,
                activeCommand.ErrorMessage);
        }

        var cmd = new ChargerCommand
        {
            Id = Guid.NewGuid(),
            ChargerId = session.ChargerId,
            SessionId = session.Id,
            Type = type,
            Status = CommandStatus.QUEUED,
            RequestedAt = DateTime.UtcNow
        };

        await _commands.AddAsync(cmd, ct);
        await _commands.SaveChangesAsync(ct);

        var topic = $"chargers/{charger.ChargerCode}/commands";
        var payload = JsonSerializer.Serialize(new
        {
            commandId = cmd.Id,
            type = cmd.Type.ToString(),
            sessionId = session.Id,
            targetAmount = type == CommandType.START ? session.TargetAmount : null
        }, new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });
        await _mqttPublisher.PublishAsync(topic, payload, ct);

        return new CommandResponse(cmd.Id, cmd.ChargerId, cmd.SessionId, cmd.Type, cmd.Status, cmd.RequestedAt, null, null, null);
    }

    public async Task AckAsync(string chargerCode, Guid commandId, AckCommandRequest req, CancellationToken ct)
    {
        var charger = await _chargers.FindByCodeAsync(chargerCode, ct)
            ?? throw new InvalidOperationException("ChargerCode không tồn tại.");

        var cmd = await _commands.FindByIdAsync(commandId, ct)
            ?? throw new InvalidOperationException("Command không tồn tại.");

        if (cmd.ChargerId != charger.Id)
            throw new InvalidOperationException("Command không thuộc charger này.");

        if (cmd.Status == CommandStatus.ACKED || cmd.Status == CommandStatus.FAILED)
            return;

        var session = await _sessions.FindByIdAsync(cmd.SessionId, ct)
            ?? throw new InvalidOperationException("Session không tồn tại.");

        Invoice? endedInvoice = null;
        var stopReason = "UNKNOWN";
        DateTime? endedAt = null;

        if (!req.Success)
        {
            cmd.Status = CommandStatus.FAILED;
            cmd.FailedAt = DateTime.UtcNow;
            cmd.ErrorMessage = req.ErrorMessage;
            cmd.ResponsePayload = req.ResponsePayload;
            session.State = SessionState.FAILED;
        }
        else
        {
            cmd.Status = CommandStatus.ACKED;
            cmd.AckedAt = DateTime.UtcNow;
            cmd.ResponsePayload = req.ResponsePayload;

            switch (cmd.Type)
            {
                case CommandType.START:
                    var startGuardResult = await _startGuard.CheckAsync(session.UserId, ct, session.Id);
                    if (startGuardResult.IsBlocked)
                    {
                        cmd.Status = CommandStatus.FAILED;
                        cmd.AckedAt = null;
                        cmd.FailedAt = DateTime.UtcNow;
                        cmd.ErrorMessage = startGuardResult.Message;
                        await _startGuard.NotifyBlockedAsync(session.UserId, startGuardResult, ct);
                        break;
                    }

                    session.State = SessionState.RUNNING;
                    session.StartAt ??= DateTime.UtcNow;
                    charger.Status = ChargerStatus.OCCUPIED;
                    break;

                case CommandType.PAUSE:
                    session.State = SessionState.PAUSED;
                    break;

                case CommandType.RESUME:
                    session.State = SessionState.RUNNING;
                    break;

                case CommandType.STOP:
                    session.State = SessionState.STOPPED;
                    session.EndAt ??= DateTime.UtcNow;

                    // Chỉ giải phóng charger nếu đang OCCUPIED.
                    // Nếu admin đã đổi sang FAULT/MAINTENANCE trước khi ACK về,
                    // giữ nguyên trạng thái đó — không override.
                    if (charger.Status == ChargerStatus.OCCUPIED)
                        charger.Status = ChargerStatus.AVAILABLE;

                    endedInvoice = await _invoices.FindBySessionIdAsync(session.Id, ct);
                    if (endedInvoice == null)
                    {
                        var booking = await _bookings.GetActiveBookingForUserAndChargerAsync(session.UserId, session.ChargerId, ct);
                        var pricePerKwh = session.AppliedPricePerKwh ?? charger.PricePerKwh;
                        session.Cost = decimal.Round(session.EnergyKwh * pricePerKwh, 0, MidpointRounding.AwayFromZero);
                        decimal payableAmount = session.Cost;

                        if (booking != null)
                        {
                            payableAmount = Math.Max(0m, session.Cost - booking.BookingFee);
                            booking.Status = BookingStatus.Completed;
                        }

                        var originalPayableAmount = payableAmount;
                        var discountedPayableAmount = await _loyalty.ApplyChargingMembershipDiscountAsync(session.UserId, originalPayableAmount, ct);
                        discountedPayableAmount = decimal.Round(discountedPayableAmount, 0, MidpointRounding.AwayFromZero);
                        var membershipDiscount = originalPayableAmount - discountedPayableAmount;

                        var invoiceStatus = discountedPayableAmount == 0m ? InvoiceStatus.PAID : InvoiceStatus.UNPAID;
                        endedInvoice = new Invoice
                        {
                            Id = Guid.NewGuid(),
                            SessionId = session.Id,
                            UserId = session.UserId,
                            OriginalAmount = originalPayableAmount,
                            DiscountAmount = membershipDiscount,
                            Amount = discountedPayableAmount,
                            Currency = session.Currency,
                            Status = invoiceStatus,
                            PaidAt = invoiceStatus == InvoiceStatus.PAID ? DateTime.UtcNow : null
                        };
                        await _invoices.AddAsync(endedInvoice, ct);
                    }

                    session.State = SessionState.BILLED;
                    endedAt = session.EndAt;

                    // Xác định lý do dừng:
                    // - Charger đang FAULT      → admin bắt dừng do sự cố
                    // - Charger đang MAINTENANCE → admin đưa vào bảo trì
                    // - Cost >= TargetAmount     → đầy pin / đủ tiền
                    // - Còn lại                  → người dùng bấm STOP thủ công
                    if (charger.Status == ChargerStatus.FAULT)
                        stopReason = "CHARGER_FAULT";
                    else if (charger.Status == ChargerStatus.MAINTENANCE)
                        stopReason = "CHARGER_MAINTENANCE";
                    else if (session.TargetAmount.HasValue &&
                             session.TargetAmount.Value > 0 &&
                             session.Cost >= session.TargetAmount.Value)
                        stopReason = "TARGET_AMOUNT_REACHED";
                    else
                        stopReason = "MANUAL_STOP";
                    break;
            }
        }

        session.UpdatedAt = DateTime.UtcNow;
        charger.UpdatedAt = DateTime.UtcNow;

        await _uow.SaveChangesAsync(ct);

        if (endedInvoice != null && endedAt.HasValue)
        {
            // SignalR → mobile đang mở app nhận real-time
            await _notifier.NotifySessionEndedAsync(
                session.Id,
                session.State.ToString(),
                stopReason,
                session.Cost,
                session.EnergyKwh,
                endedInvoice.Id,
                endedInvoice.Amount,
                endedInvoice.Currency,
                endedAt.Value,
                ct);

            // FCM push → chỉ gửi khi trụ sạc lỗi hoặc bảo trì,
            // vì đây là tình huống bất ngờ — user có thể không mở app.
            if (stopReason is "CHARGER_FAULT" or "CHARGER_MAINTENANCE")
            {
                var pushBody = stopReason == "CHARGER_FAULT"
                    ? $"Trụ sạc gặp sự cố. Phiên sạc của bạn đã được kết thúc tự động. Tổng chi phí: {endedInvoice.Amount:N0} {endedInvoice.Currency}."
                    : $"Trụ sạc đang được bảo trì. Phiên sạc của bạn đã được kết thúc tự động. Tổng chi phí: {endedInvoice.Amount:N0} {endedInvoice.Currency}.";

                await _notifications.SendPushNotificationAsync(
                    session.UserId,
                    title: "Phiên sạc đã kết thúc",
                    body: pushBody,
                    type: NotificationType.SESSION,
                    data: JsonSerializer.Serialize(new
                    {
                        sessionId = session.Id,
                        invoiceId = endedInvoice.Id,
                        stopReason
                    }));
            }
        }
    }

    /// <summary>
    /// Tìm phiên sạc đang RUNNING/PAUSED của charger và publish lệnh STOP lên ESP32 qua MQTT.
    /// Toàn bộ luồng kết thúc (invoice, BILLED, SignalR, FCM push) được xử lý trong AckAsync
    /// khi ESP32 gửi ACK trả về — đảm bảo nhất quán với luồng STOP thông thường.
    /// Lưu ý: ChargerService phải lưu charger.Status = FAULT vào DB TRƯỚC khi gọi method này,
    /// để AckAsync có thể nhận diện stopReason = "CHARGER_FAULT" qua charger.Status.
    /// </summary>
    public async Task ForceStopByFaultAsync(Guid chargerId, CancellationToken ct)
    {
        // Tìm phiên sạc đang RUNNING hoặc PAUSED
        var activeStates = new[] { SessionState.RUNNING, SessionState.PAUSED };
        ChargingSession? session = null;

        foreach (var state in activeStates)
        {
            var (results, _) = await _sessions.SearchAsync(
                userId: null, chargerId: chargerId,
                state: state,
                from: null, to: null,
                page: 1, pageSize: 1, ct);
            session = results.FirstOrDefault();
            if (session != null) break;
        }

        if (session == null)
            return; // Không có phiên sạc đang hoạt động — nothing to do

        // Publish STOP command → ESP32 nhận, dừng sạc, gửi ACK → AckAsync xử lý phần còn lại
        await QueueAsync(session.Id, CommandType.STOP, ct);
    }
}
