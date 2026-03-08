namespace Backend.Application.DTOs.Telemetry;

public record TelemetryIngestRequest(
    Guid SessionId,
    DateTime Ts,
    decimal EnergyWhTotal,
    decimal? Voltage,
    decimal? Current,
    decimal? PowerW,
    decimal? TemperatureC,
    string? PayloadJson
);
public class TelemetryResponse
{
    public double Voltage { get; set; }
    public double Current { get; set; }
    public double PowerW { get; set; }
    public decimal EnergyKwh { get; set; }
    public decimal CurrentCost { get; set; }
    public DateTime LastUpdated { get; set; }
}