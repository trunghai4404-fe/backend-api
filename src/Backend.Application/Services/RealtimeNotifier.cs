using Backend.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Services;

public class RealtimeNotifier : IRealtimeNotifier
{
    private readonly ILogger<RealtimeNotifier> _logger;
    private readonly IChargingHubContext _hubContext;

    public RealtimeNotifier(ILogger<RealtimeNotifier> logger, IChargingHubContext hubContext)
    {
        _logger = logger;
        _hubContext = hubContext;
    }

    public async Task NotifyTelemetryAsync(Guid sessionId, string chargerCode, string sessionState, decimal energyKwh, decimal cost, decimal? lastWhTotal, decimal? voltage, decimal? current, decimal? powerW, CancellationToken ct)
    {
        var payload = new
        {
            SessionId = sessionId,
            ChargerCode = chargerCode,
            State = sessionState,
            EnergyKwh = energyKwh,
            EnergyWhTotal = lastWhTotal,
            Voltage = voltage,
            Current = current,
            PowerW = powerW,
            Cost = cost,
            Timestamp = DateTime.UtcNow
        };

        await _hubContext.SendTelemetryToGroupAsync(sessionId.ToString(), payload, ct);

        _logger.LogInformation(
            "Realtime pushed: Session={SessionId}, State={State}, Energy={EnergyKwh}kWh, Cost={Cost}",
            sessionId, sessionState, energyKwh, cost);
    }

    public async Task NotifySessionEndedAsync(
        Guid sessionId,
        string sessionState,
        string stopReason,
        decimal finalCost,
        decimal energyKwh,
        Guid invoiceId,
        decimal payableAmount,
        string currency,
        DateTime endedAt,
        CancellationToken ct)
    {
        var payload = new
        {
            SessionId = sessionId,
            State = sessionState,
            StopReason = stopReason,
            FinalCost = finalCost,
            EnergyKwh = energyKwh,
            InvoiceId = invoiceId,
            PayableAmount = payableAmount,
            Currency = currency,
            EndedAt = endedAt,
            Timestamp = DateTime.UtcNow
        };

        await _hubContext.SendSessionEndedToGroupAsync(sessionId.ToString(), payload, ct);

        _logger.LogInformation(
            "Session ended pushed: Session={SessionId}, State={State}, Reason={Reason}, Invoice={InvoiceId}, Payable={PayableAmount}",
            sessionId, sessionState, stopReason, invoiceId, payableAmount);
    }

    public async Task NotifyChargingStartBlockedAsync(
        Guid userId,
        int unpaidInvoiceCount,
        int unpaidInvoiceLimit,
        string message,
        CancellationToken ct)
    {
        var payload = new
        {
            UserId = userId,
            ReasonCode = "UNPAID_INVOICE_LIMIT_REACHED",
            Message = message,
            UnpaidInvoiceCount = unpaidInvoiceCount,
            UnpaidInvoiceLimit = unpaidInvoiceLimit,
            Timestamp = DateTime.UtcNow
        };

        await _hubContext.SendChargingStartBlockedToUserAsync(userId.ToString(), payload, ct);

        _logger.LogInformation(
            "Charging start blocked pushed: User={UserId}, UnpaidInvoices={UnpaidInvoiceCount}, Limit={UnpaidInvoiceLimit}",
            userId, unpaidInvoiceCount, unpaidInvoiceLimit);
    }
}
