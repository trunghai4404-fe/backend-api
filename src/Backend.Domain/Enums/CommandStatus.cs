namespace Backend.Domain.Enums;

public enum CommandStatus
{
    QUEUED = 0,
    SEND = 1,
    ACKED = 2,
    FAILED = 3,
    TIMEOUT = 4,
}