namespace Backend.Domain.Enums;

public enum SessionState
{
    CREATED = 0,     // Đã tạo phiên sạc
    RUNNING = 1,     // Đang sạc
    PAUSED = 2,      // Tạm dừng
    STOPPED = 3,     // Dừng (có thể resume)
    BILLED = 4,      // Đã kết thúc và chờ thanh toán
    COMPLETE = 5,    // Đã thanh toán xong
    FAILED = 6,      // Thất bại
    CANCALLED = 7    // Đã hủy
}