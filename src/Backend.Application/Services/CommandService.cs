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
        PricingService pricing)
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

                        payableAmount = await _loyalty.ApplyChargingMembershipDiscountAsync(session.UserId, payableAmount, ct);
                        payableAmount = decimal.Round(payableAmount, 0, MidpointRounding.AwayFromZero);

                        var invoiceStatus = payableAmount == 0m ? InvoiceStatus.PAID : InvoiceStatus.UNPAID;
                        endedInvoice = new Invoice
                        {
                            Id = Guid.NewGuid(),
                            SessionId = session.Id,
                            UserId = session.UserId,
                            OriginalAmount = payableAmount,
                            DiscountAmount = 0m,
                            Amount = payableAmount,
                            Currency = session.Currency,
                            Status = invoiceStatus,
                            PaidAt = invoiceStatus == InvoiceStatus.PAID ? DateTime.UtcNow : null
                        };
                        await _invoices.AddAsync(endedInvoice, ct);
                    }

                    session.State = SessionState.BILLED;
                    endedAt = session.EndAt;
                    stopReason = session.TargetAmount.HasValue &&
                        session.TargetAmount.Value > 0 &&
                        session.Cost >= session.TargetAmount.Value
                            ? "TARGET_AMOUNT_REACHED"
                            : "MANUAL_STOP";
                    break;
            }
        }

        session.UpdatedAt = DateTime.UtcNow;
        charger.UpdatedAt = DateTime.UtcNow;

        await _uow.SaveChangesAsync(ct);

        if (endedInvoice != null && endedAt.HasValue)
        {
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
        }
    }
}
