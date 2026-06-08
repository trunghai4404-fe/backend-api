using System;
using System.Collections.Generic;

namespace Backend.Application.DTOs.Users;

public class UpdateUserLocationResponse
{
    public bool Success { get; set; }
    public bool SuggestionSent { get; set; }
    public string? Reason { get; set; }
    public List<StationSuggestionDto>? SuggestedStations { get; set; }
}

public class StationSuggestionDto
{
    public Guid StationId { get; set; }
    public string StationName { get; set; } = string.Empty;
    public decimal DistanceKm { get; set; }
    public int AvailableChargers { get; set; }
}
