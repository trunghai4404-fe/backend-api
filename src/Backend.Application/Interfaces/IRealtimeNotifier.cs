namespace Backend.Application.Interfaces;

public interface IRealtimeNotifier
{
    Task NotifyTelemetryAsync(
        Guid sessionId, 
        string chargerCode, 
        string sessionState, 
        decimal energyKwh, 
        decimal cost, 
        decimal? lastWhTotal,
        decimal? voltage,
        decimal? current,
        decimal? powerW,
        CancellationToken ct);

    Task NotifySessionEndedAsync(
        Guid sessionId,
        string sessionState,
        string stopReason,
        decimal finalCost,
        decimal energyKwh,
        Guid invoiceId,
        decimal payableAmount,
        string currency,
        DateTime endedAt,
        CancellationToken ct);

    Task NotifyChargingStartBlockedAsync(
        Guid userId,
        int unpaidInvoiceCount,
        int unpaidInvoiceLimit,
        string message,
        CancellationToken ct);
}
