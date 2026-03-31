namespace Backend.Domain.Enums;

public enum ChargerStatus
{
    AVAILABLE = 0,
    OCCUPIED = 1,
    OFFLINE = 2,
    FAULT = 3,
    MAINTENANCE = 4,
    RESERVED = 5    // Đang được đặt chỗ trước (Smart Booking)
}