using Backend.Application.DTOs.Mqtt;
using Backend.Application.Interfaces;
using Backend.Application.Services;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Mqtt.Handlers;

public class TelemetryHandler : ITelemetryHandler
{
    private readonly IChargerRepository _chargers;
    private readonly IChargingSessionRepository _sessions;
    private readonly IChargingTelemetryRepository _telemetry;
    private readonly IInvoiceRepository _invoices;
    private readonly IBookingRepository _bookings;
    private readonly IChargerCommandRepository _commands;
    private readonly IUnitOfWork _uow;
    private readonly IRealtimeNotifier _notifier;
    private readonly CommandService _commandService;
    private readonly ILogger<TelemetryHandler> _logger;
    private readonly LoyaltyService _loyalty;
    private readonly RawSignalSamplingService _sampling;

    public TelemetryHandler(
        IChargerRepository chargers,
        IChargingSessionRepository sessions,
        IChargingTelemetryRepository telemetry,
        IInvoiceRepository invoices,
        IBookingRepository bookings,
        IChargerCommandRepository commands,
        IUnitOfWork uow,
        IRealtimeNotifier notifier,
        CommandService commandService,
        ILogger<TelemetryHandler> logger,
        LoyaltyService loyalty,
        RawSignalSamplingService sampling)
    {
        _chargers = chargers;
        _sessions = sessions;
        _telemetry = telemetry;
        _invoices = invoices;
        _bookings = bookings;
        _commands = commands;
        _uow = uow;
        _notifier = notifier;
        _commandService = commandService;
        _logger = logger;
        _loyalty = loyalty;
        _sampling = sampling;
    }

    public async Task HandleAsync(string chargerCode, TelemetryMsg msg, CancellationToken ct)
    {
        var charger = await _chargers.FindByCodeAsync(chargerCode, ct)
            ?? throw new InvalidOperationException("Charger not found.");

        var session = await _sessions.FindByIdAsync(msg.SessionId, ct)
            ?? throw new InvalidOperationException("Session not found.");

        if (session.ChargerId != charger.Id) return;

        var ts = (msg.Ts ?? DateTimeOffset.UtcNow).UtcDateTime;
        var wasActive = session.State == SessionState.RUNNING || session.State == SessionState.PAUSED;

        if (_sampling.ShouldPersistTelemetry(session.Id, ts, msg.State, wasActive))
        {
            await _telemetry.AddAsync(new ChargingTelemetry
            {
                ChargerId = charger.Id,
                SessionId = session.Id,
                Ts = ts,
                Voltage = msg.Voltage,
                Current = msg.Current,
                PowerW = msg.PowerW,
                EnergyWhTotal = msg.EnergyWhTotal,
                TemperatureC = msg.TemperatureC,
                PayloadJson = msg.PayloadJson
            }, ct);
        }

        charger.LastSeenAt = DateTime.UtcNow;

        decimal deltaWh = 0m;
        if (session.LastEnergyWhTotal.HasValue)
        {
            deltaWh = msg.EnergyWhTotal - session.LastEnergyWhTotal.Value;
            if (deltaWh < 0) deltaWh = 0;
        }

        session.LastEnergyWhTotal = msg.EnergyWhTotal;

        var deltaKwh = deltaWh / 1000m;
        if (wasActive)
        {
            session.EnergyKwh += deltaKwh;
            var pricePerKwh = session.AppliedPricePerKwh ?? charger.PricePerKwh;
            session.Cost += deltaKwh * pricePerKwh;
        }

        Invoice? endedInvoice = null;
        var stopReason = "UNKNOWN";
        DateTime? endedAt = null;

        if (msg.State == "RUNNING" && session.State == SessionState.PAUSED)
            session.State = SessionState.RUNNING;
        else if (msg.State == "PAUSED" && session.State == SessionState.RUNNING)
            session.State = SessionState.PAUSED;
        else if (msg.State == "STOPPED" && wasActive)
        {
            var activeStopCommand = await _commands.FindActiveBySessionAndTypeAsync(session.Id, CommandType.STOP, ct);

            if (activeStopCommand != null)
            {
                session.State = SessionState.STOPPED;
                session.EndAt ??= DateTime.UtcNow;
                charger.Status = ChargerStatus.AVAILABLE;
            }
            else
            {
                endedInvoice = await FinalizeStoppedSessionAsync(session, charger, ct);
                endedAt = session.EndAt;
                stopReason = session.TargetAmount.HasValue &&
                    session.TargetAmount.Value > 0 &&
                    session.Cost >= session.TargetAmount.Value
                        ? "TARGET_AMOUNT_REACHED"
                        : "MANUAL_STOP";
            }
        }

        await _uow.SaveChangesAsync(ct);

        if (session.State == SessionState.RUNNING && session.TargetAmount.HasValue && session.TargetAmount.Value > 0 && session.Cost >= session.TargetAmount.Value)
        {
            try
            {
                await _commandService.QueueAsync(session.Id, CommandType.STOP, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Cannot queue automatic STOP command: {Msg}", ex.Message);
            }
        }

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

        await _notifier.NotifyTelemetryAsync(
            session.Id,
            chargerCode,
            session.State.ToString(),
            session.EnergyKwh,
            session.Cost,
            msg.EnergyWhTotal,
            msg.Voltage,
            msg.Current,
            msg.PowerW,
            ct);
    }

    private async Task<Invoice> FinalizeStoppedSessionAsync(ChargingSession session, Charger charger, CancellationToken ct)
    {
        session.EndAt ??= DateTime.UtcNow;
        charger.Status = ChargerStatus.AVAILABLE;

        var invoice = await _invoices.FindBySessionIdAsync(session.Id, ct);
        if (invoice == null)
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
            invoice = new Invoice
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

            await _invoices.AddAsync(invoice, ct);
        }

        session.State = SessionState.BILLED;
        return invoice;
    }
}
