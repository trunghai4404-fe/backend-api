using System.Data;
using Backend.Domain.Enums;
using CommandType = Backend.Domain.Enums.CommandType;

namespace Backend.Application.DTOs.Command;

public record CommandResponse(
    Guid Id,
    Guid ChargerId,
    Guid SessionId,
    CommandType Type,
    CommandStatus Status,
    DateTime RequestedAt,
    DateTime? AckedAt,
    DateTime? FailedAt,
    string? ErrorMessage
);

public record AckCommandRequest(
    bool Success,
    string? ResponsePayload,
    string? ErrorMessage
);