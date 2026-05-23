using System.Collections.Concurrent;

namespace Backend.Application.Services;

public class RawSignalSamplingService
{
    private static readonly TimeSpan HeartbeatSampleInterval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan TelemetrySampleInterval = TimeSpan.FromSeconds(30);

    private readonly ConcurrentDictionary<Guid, HeartbeatSampleState> _heartbeats = new();
    private readonly ConcurrentDictionary<Guid, TelemetrySampleState> _telemetry = new();

    public bool ShouldPersistHeartbeat(Guid chargerId, DateTime ts, string? status)
    {
        var normalizedStatus = NormalizeStatus(status);
        var state = _heartbeats.GetOrAdd(chargerId, _ => new HeartbeatSampleState());

        lock (state)
        {
            var firstSample = state.LastPersistedAt == DateTime.MinValue;
            var statusChanged = !string.Equals(state.Status, normalizedStatus, StringComparison.OrdinalIgnoreCase);
            var sampleDue = ts >= state.LastPersistedAt.Add(HeartbeatSampleInterval);

            if (!firstSample && !statusChanged && !sampleDue)
            {
                return false;
            }

            state.LastPersistedAt = ts;
            state.Status = normalizedStatus;
            return true;
        }
    }

    public bool ShouldPersistTelemetry(Guid sessionId, DateTime ts, string? state, bool isActive)
    {
        var isFinalSample = string.Equals(state, "STOPPED", StringComparison.OrdinalIgnoreCase);
        if (!isActive && !isFinalSample)
        {
            return false;
        }

        var sample = _telemetry.GetOrAdd(sessionId, _ => new TelemetrySampleState());

        lock (sample)
        {
            var firstSample = sample.LastPersistedAt == DateTime.MinValue;
            var sampleDue = ts >= sample.LastPersistedAt.Add(TelemetrySampleInterval);

            if (!firstSample && !isFinalSample && !sampleDue)
            {
                return false;
            }

            sample.LastPersistedAt = ts;
            return true;
        }
    }

    private static string? NormalizeStatus(string? status)
        => string.IsNullOrWhiteSpace(status) ? null : status.Trim().ToUpperInvariant();

    private sealed class HeartbeatSampleState
    {
        public DateTime LastPersistedAt { get; set; } = DateTime.MinValue;
        public string? Status { get; set; }
    }

    private sealed class TelemetrySampleState
    {
        public DateTime LastPersistedAt { get; set; } = DateTime.MinValue;
    }
}
