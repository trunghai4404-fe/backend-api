namespace Backend.Application.DTOs.Users;

public class UpdateUserLocationRequest
{
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal? Accuracy { get; set; }
    public string Source { get; set; } = null!; // "APP_OPEN", "LOCATION_UPDATE", "MANUAL_REFRESH"
}
