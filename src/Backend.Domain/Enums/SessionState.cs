namespace Backend.Domain.Enums;

public enum SessionState
{
    CREATED = 0,
    RUNNING = 1,
    PAUSED = 2,
    STOPPED = 3,
    BILLED = 4,
    FAILED = 5,
    CANCALLED = 6
}