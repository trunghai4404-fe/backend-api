namespace Backend.Domain.Enums;

public enum BookingStatus
{
    Pending = 0,    // Đang chờ khách đến
    Active = 1,     // Khách đã quét QR, bắt đầu sạc
    Cancelled = 2,  // Đã hủy (timeout hoặc trụ lỗi)
    Completed = 3   // Hoàn thành
}
