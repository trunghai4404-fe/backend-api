using Backend.Domain.Common;
using Backend.Domain.Enums;

namespace Backend.Domain.Entities;

public class Booking : BaseEntity
{
    public Guid Id { get; set; }

    /// <summary>UserId của người đặt chỗ</summary>
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>ChargerId của trụ được đặt</summary>
    public Guid ChargerId { get; set; }
    public Charger Charger { get; set; } = null!;

    /// <summary>Thời điểm booking được tạo (bắt đầu tính timeout)</summary>
    public DateTime StartTime { get; set; }

    /// <summary>Thời điểm hết hạn check-in (= StartTime + thời gian di chuyển)</summary>
    public DateTime ExpiryTime { get; set; }

    /// <summary>Phí giữ chỗ đã trừ từ ví (30.000 VND/km)</summary>
    public decimal BookingFee { get; set; }

    /// <summary>Khoảng cách từ user đến trụ (km) tại thời điểm đặt</summary>
    public double DistanceKm { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    /// <summary>Mã booking hiển thị cho người dùng (BK-XXXXXXXX)</summary>
    public string BookingCode { get; set; } = null!;
}
