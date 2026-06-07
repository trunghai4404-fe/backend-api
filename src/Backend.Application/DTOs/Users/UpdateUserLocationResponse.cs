namespace Backend.Application.DTOs.Users;

public class UpdateUserLocationResponse
{
    public bool Success { get; set; }
    public bool SuggestionSent { get; set; }
    public string? Reason { get; set; }
}
