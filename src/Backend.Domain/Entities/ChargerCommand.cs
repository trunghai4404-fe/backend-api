using System.Data;
using Backend.Domain.Common;
using Backend.Domain.Enums;
using CommandType = Backend.Domain.Enums.CommandType;

namespace Backend.Domain.Entities;

public class ChargerCommand : BaseEntity
{
    public Guid Id { get; set; }
    public Guid ChargerId { get; set; }
    public Charger Charger { get; set; } = null!;
    public Guid SessionId { get; set; }
    public ChargingSession Session { get; set; } = null!;
    public CommandType Type { get; set; }
    public CommandStatus Status { get; set; } = CommandStatus.QUEUED;
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AckedAt { get; set; }
    public DateTime? FailedAt { get; set; }
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
    public string? ErrorMessage { get; set; }
}