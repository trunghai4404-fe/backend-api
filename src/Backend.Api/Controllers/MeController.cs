using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Backend.Application.DTOs.Users;
using Backend.Application.DTOs.Common;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Infrastructure.Persistence;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/me")]
[Authorize]
public class MeController : ControllerBase
{
    private readonly IUserLocationService _locationService;
    private readonly IStationSuggestionService _suggestionService;
    private readonly AppDbContext _db;

    public MeController(
        IUserLocationService locationService,
        IStationSuggestionService suggestionService,
        AppDbContext db)
    {
        _locationService = locationService;
        _suggestionService = suggestionService;
        _db = db;
    }

    [HttpPost("location")]
    public async Task<IActionResult> UpdateLocation([FromBody] UpdateUserLocationRequest req, CancellationToken ct)
    {
        var userId = GetUserId();
        var res = await _locationService.UpdateLocationAsync(userId, req, ct);
        
        if (!res.Success)
        {
            return BadRequest(ApiResponse.Fail(res.Reason ?? "Không thể cập nhật vị trí.", res.Reason ?? "LOCATION_ERROR"));
        }
        
        return Ok(ApiResponse.Ok(res));
    }

    [HttpPost("station-suggestions/{id:guid}/opened")]
    public async Task<IActionResult> TrackOpened(Guid id, CancellationToken ct)
    {
        var userId = GetUserId();
        var success = await _suggestionService.TrackNotificationOpenedAsync(id, userId, ct);
        if (!success)
        {
            return NotFound(ApiResponse.Fail("Không tìm thấy log gợi ý trạm sạc.", "NOT_FOUND"));
        }
        return Ok(ApiResponse.Ok("Đã ghi nhận người dùng mở thông báo gợi ý trạm sạc."));
    }

    [HttpGet("notification-preferences")]
    public async Task<IActionResult> GetNotificationPreferences(CancellationToken ct)
    {
        var userId = GetUserId();
        var prefs = await _db.UserNotificationPreferences.FirstOrDefaultAsync(x => x.UserId == userId, ct);
        
        if (prefs == null)
        {
            prefs = new UserNotificationPreference
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                NearbyStationSuggestionEnabled = true,
                PromotionEnabled = true,
                SessionEnabled = true,
                PaymentEnabled = true
            };
            await _db.UserNotificationPreferences.AddAsync(prefs, ct);
            await _db.SaveChangesAsync(ct);
        }

        return Ok(ApiResponse.Ok(new
        {
            nearbyStationSuggestionEnabled = prefs.NearbyStationSuggestionEnabled,
            promotionEnabled = prefs.PromotionEnabled,
            sessionEnabled = prefs.SessionEnabled,
            paymentEnabled = prefs.PaymentEnabled
        }));
    }

    [HttpPut("notification-preferences")]
    public async Task<IActionResult> UpdateNotificationPreferences([FromBody] UpdateNotificationPreferencesRequest req, CancellationToken ct)
    {
        var userId = GetUserId();
        var prefs = await _db.UserNotificationPreferences.FirstOrDefaultAsync(x => x.UserId == userId, ct);

        if (prefs == null)
        {
            prefs = new UserNotificationPreference
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                NearbyStationSuggestionEnabled = req.NearbyStationSuggestionEnabled,
                PromotionEnabled = req.PromotionEnabled,
                SessionEnabled = req.SessionEnabled,
                PaymentEnabled = req.PaymentEnabled
            };
            await _db.UserNotificationPreferences.AddAsync(prefs, ct);
        }
        else
        {
            prefs.NearbyStationSuggestionEnabled = req.NearbyStationSuggestionEnabled;
            prefs.PromotionEnabled = req.PromotionEnabled;
            prefs.SessionEnabled = req.SessionEnabled;
            prefs.PaymentEnabled = req.PaymentEnabled;
        }

        await _db.SaveChangesAsync(ct);
        return Ok(ApiResponse.Ok("Cập nhật cài đặt nhận thông báo thành công."));
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}
