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
}
