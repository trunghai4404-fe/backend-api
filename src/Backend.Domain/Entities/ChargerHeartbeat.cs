using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class ChargerHeartbeat : BaseEntity
{
    public long Id { get; set; }
    public Guid ChargerId { get; set; }
    public Charger Charger { get; set; } = null!;
    public DateTime Ts { get; set; }
    public string? DeviceStatus { get; set; }  // "ONLINE", "OFFLINE"
    public int? Rssi { get; set; }              // WiFi signal strength (dBm)
    public string? FirmwareVersion { get; set; }
    public string? IpAddress { get; set; }
    public string? PayloadJson { get; set; }
}

