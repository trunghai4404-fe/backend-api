using System.Security.Claims;
using Backend.Application.DTOs.Common;
using Backend.Application.DTOs.Vehicles;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Api.Controllers;

[ApiController]
[Route("api/v1/vehicles")]
public class VehiclesController : ControllerBase
{
    private readonly VehicleService _vehicleService;
    private readonly IWebHostEnvironment _env;
    private readonly string _baseUrl;

    public VehiclesController(
        VehicleService vehicleService,
        IWebHostEnvironment env,
        IConfiguration config)
    {
        _vehicleService = vehicleService;
        _env = env;
        _baseUrl = config["BaseUrl"] ?? "http://localhost:5178";
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? brand, CancellationToken ct)
    {
        bool includeInactive = User.Identity?.IsAuthenticated == true && User.IsInRole("ADMIN");

        var result = string.IsNullOrWhiteSpace(brand)
            ? await _vehicleService.GetAllVehiclesAsync(includeInactive, ct)
            : await _vehicleService.GetByBrandAsync(brand, includeInactive, ct);

        return Ok(ApiResponse.Ok(result));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        try
        {
            var result = await _vehicleService.GetByIdAsync(id, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, "NOT_FOUND"));
        }
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> CreateVehicle(
        [FromBody] CreateVehicleModelRequest req,
        CancellationToken ct)
    {
        try
        {
            var result = await _vehicleService.CreateVehicleAsync(req, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "CREATE_ERROR"));
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> UpdateVehicle(
        Guid id,
        [FromBody] UpdateVehicleModelRequest req,
        CancellationToken ct)
    {
        try
        {
            var result = await _vehicleService.UpdateVehicleAsync(id, req, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, "NOT_FOUND"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "VALIDATION_ERROR"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "UPDATE_ERROR"));
        }
    }

    [HttpPost("{id:guid}/image")]
    [Authorize(Roles = "ADMIN")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadVehicleImage(
        Guid id,
        IFormFile file,
        CancellationToken ct)
    {
        try
        {
            var result = await _vehicleService.UploadVehicleImageAsync(id, file, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, "NOT_FOUND"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "INVALID_FILE"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "UPLOAD_ERROR"));
        }
    }

    [HttpDelete("{id:guid}/image")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> RemoveVehicleImage(Guid id, CancellationToken ct)
    {
        try
        {
            var result = await _vehicleService.RemoveVehicleImageAsync(id, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, "NOT_FOUND"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "DELETE_IMAGE_ERROR"));
        }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> DeleteVehicle(Guid id, CancellationToken ct)
    {
        try
        {
            var message = await _vehicleService.DeleteVehicleAsync(id, ct);
            return Ok(ApiResponse.Ok(message));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(ApiResponse.Fail(ex.Message, "NOT_FOUND"));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "DELETE_ERROR"));
        }
    }

    [HttpPost("{vehicleId:guid}/journey-calc")]
    public async Task<IActionResult> CalcJourneyByVehicle(
        Guid vehicleId,
        [FromBody] JourneyCalcWithPriceRequest req,
        CancellationToken ct)
    {
        try
        {
            var calcReq = new JourneyCalcRequest(req.DistanceKm, req.CurrentBatteryPct, req.SafetyBufferPct);
            var result = await _vehicleService.CalculateJourneyByVehicleAsync(vehicleId, req.PricePerKwh, calcReq, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (Exception ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "CALC_ERROR"));
        }
    }

    [HttpPatch("/api/v1/users/me/vehicle")]
    [Authorize]
    public async Task<IActionResult> UpdateMyVehicle(
        [FromBody] UpdateMyVehicleRequest req,
        CancellationToken ct)
    {
        try
        {
            var message = await _vehicleService.UpdateMyVehicleAsync(GetUserId(), req, ct);
            return Ok(ApiResponse.Ok(message));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "UPDATE_ERROR"));
        }
    }

    [HttpPost("/api/v1/chargers/{chargerId:guid}/journey-calc")]
    [Authorize]
    public async Task<IActionResult> CalcJourneyAtCharger(
        Guid chargerId,
        [FromBody] JourneyCalcRequest req,
        CancellationToken ct)
    {
        try
        {
            var result = await _vehicleService.CalculateJourneyAsync(GetUserId(), chargerId, req, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "CALC_ERROR"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "BAD_REQUEST"));
        }
    }

    [HttpPost("/api/v1/journey-calc")]
    [Authorize]
    public async Task<IActionResult> CalcJourneyOnRoute(
        [FromBody] JourneyCalcOnRouteRequest req,
        CancellationToken ct)
    {
        try
        {
            var result = await _vehicleService.CalculateJourneyOnRouteAsync(GetUserId(), req, ct);
            return Ok(ApiResponse.Ok(result));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "CALC_ERROR"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ApiResponse.Fail(ex.Message, "BAD_REQUEST"));
        }
    }

    [HttpGet("debug/static-files")]
    public IActionResult DebugStaticFiles()
    {
        var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var imageFolder = Path.Combine(webRoot, "images", "vehicles");
        var files = Directory.Exists(imageFolder) ? Directory.GetFiles(imageFolder) : Array.Empty<string>();

        return Ok(new
        {
            WebRootPath = webRoot,
            ImageFolder = imageFolder,
            ImageFolderExists = Directory.Exists(imageFolder),
            Files = files.Select(Path.GetFileName),
            BaseUrl = _baseUrl,
            SampleUrl = files.Length > 0 ? $"{_baseUrl}/images/vehicles/{Path.GetFileName(files[0])}" : null
        });
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.Parse(sub!);
    }
}

public record JourneyCalcWithPriceRequest(
    double DistanceKm,
    double CurrentBatteryPct,
    decimal PricePerKwh,
    double SafetyBufferPct = 15
);
