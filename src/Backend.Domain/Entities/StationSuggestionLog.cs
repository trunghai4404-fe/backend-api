using System;
using Backend.Domain.Common;

namespace Backend.Domain.Entities;

public class StationSuggestionLog : BaseEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    
    public Guid? StationId { get; set; }
    public Station? Station { get; set; }
    
    public Guid? NotificationId { get; set; }
    public Notification? Notification { get; set; }
    
    public decimal UserLatitude { get; set; }
    public decimal UserLongitude { get; set; }
    public decimal DistanceKm { get; set; }
    public int AvailableChargers { get; set; }
    
    public string Status { get; set; } = null!; // "PENDING", "SENT", "OPENED", "DISMISSED", "FAILED"
    
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? OpenedAt { get; set; }
}
