using System.ComponentModel.DataAnnotations;

namespace Backend.Application.DTOs.Users;

public class BindDeviceDto
{
    [Required]
    public string FcmToken { get; set; } = default!;
    
    public string? DeviceName { get; set; }
    public string? DeviceOs { get; set; }
}
