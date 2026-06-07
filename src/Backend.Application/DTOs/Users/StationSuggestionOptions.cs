namespace Backend.Application.DTOs.Users;

public class StationSuggestionOptions
{
    public bool Enabled { get; set; } = true;
    public double RadiusKm { get; set; } = 5.0;
    public double MinLocationAccuracyMeters { get; set; } = 1000.0;
    public int GlobalCooldownMinutes { get; set; } = 15;
    public int SameStationCooldownMinutes { get; set; } = 60;
    public int MaxSuggestionPerDay { get; set; } = 10;
    public double MinMoveDistanceMeters { get; set; } = 500.0;
}
