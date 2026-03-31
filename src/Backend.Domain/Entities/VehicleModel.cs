using Backend.Domain.Common;

namespace Backend.Domain.Entities;

/// <summary>
/// Thông số kỹ thuật của một dòng xe điện.
/// Dùng để tính toán lượng điện cần sạc cho một hành trình cụ thể.
/// </summary>
public class VehicleModel : BaseEntity
{
    public Guid Id { get; set; }

    /// <summary>Hãng xe: VinFast, Tesla, Hyundai...</summary>
    public string Brand { get; set; } = null!;

    /// <summary>Tên đầy đủ của dòng xe: VF8, VF9, Ioniq 5...</summary>
    public string ModelName { get; set; } = null!;

    /// <summary>Dung lượng pin (kWh). Ví dụ: 82.0 cho VinFast VF8</summary>
    public double BatteryCapacityKwh { get; set; }

    /// <summary>Mức tiêu thụ điện trung bình (kWh/km). Ví dụ: 0.18 cho VF8</summary>
    public double EnergyConsumptionKwhPerKm { get; set; }

    /// <summary>URL ảnh đại diện của xe (optional)</summary>
    public string? ImageUrl { get; set; }

    /// <summary>Có hiển thị trong danh sách không (admin có thể ẩn xe cũ)</summary>
    public bool IsActive { get; set; } = true;
}
