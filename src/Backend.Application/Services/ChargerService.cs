
using Backend.Application.DTOs.Chargers;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using System.Text.Json;

namespace Backend.Application.Services;

public class ChargerService
{
    private readonly IChargerRepository _chargers;
    private readonly IStationRepository _stations;
    private readonly CommandService _commandService;
    private readonly IMqttPublisher _mqttPublisher;
    private readonly BookingService _bookingService;

    public ChargerService(
        IChargerRepository charger,
        IStationRepository station,
        CommandService commandService,
        IMqttPublisher mqttPublisher,
        BookingService bookingService)
    {
        _chargers = charger;
        _stations = station;
        _commandService = commandService;
        _mqttPublisher = mqttPublisher;
        _bookingService = bookingService;
    }

    public async Task<PagedResult<ChargerListItem>> ListAsync(
        string? search,
        Guid? stationId,
        ChargerStatus? status,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : pageSize;
        if (pageSize > 100) pageSize = 100;

        var (chargers, total) = await _chargers.SearchAsync(search, stationId, status, page, pageSize, ct);
        var items = chargers.Select(x => new ChargerListItem(
            x.Id,
            x.StationId,
            x.ChargerCode,
            x.DisplayName,
            x.Status,
            x.MaxPowerW,
            x.PricePerKwh,
            x.LastSeenAt,
            x.CreatedAt,
            x.UpdatedAt
        )).ToList();

        return new PagedResult<ChargerListItem>(
            page,
            pageSize,
            total,
            items
        );
    }

    public async Task<IReadOnlyList<ChargerStatusSummaryItem>> GetStatusSummaryAsync(CancellationToken ct)
    {
        var groups = await _chargers.GetStatusSummaryAsync(ct);
        var summary = Enum.GetValues<ChargerStatus>()
            .Cast<ChargerStatus>()
            .Select(status => new ChargerStatusSummaryItem(
                status,
                groups.FirstOrDefault(x => x.Status == status)?.Count ?? 0
            ))
            .ToList();

        return summary;
    }

    public async Task<ChargerDetailResponse> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var charger = await _chargers.FindByIdAsync(id, ct) ??
            throw new InvalidOperationException("Thiết bị không tồn tại.");

        return new ChargerDetailResponse(
            charger.Id,
            charger.StationId,
            charger.ChargerCode,
            charger.DisplayName,
            charger.Status,
            charger.MaxPowerW,
            charger.PricePerKwh,
            charger.LastSeenAt,
            charger.CreatedAt,
            charger.UpdatedAt
        );
    }

    public async Task<PagedResult<ChargerListItem>> ListByStationAsync(
        Guid stationId,
        ChargerStatus? status,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        page = page <= 0 ? 1 : page;
        pageSize = pageSize <= 0 ? 20 : pageSize;
        if (pageSize > 100) pageSize = 100;

        var (chargers, total) = await _chargers.GetByStationAsync(stationId, status, page, pageSize, ct);
        var items = chargers.Select(x => new ChargerListItem(
            x.Id,
            x.StationId,
            x.ChargerCode,
            x.DisplayName,
            x.Status,
            x.MaxPowerW,
            x.PricePerKwh,
            x.LastSeenAt,
            x.CreatedAt,
            x.UpdatedAt
        )).ToList();

        return new PagedResult<ChargerListItem>(
                page,
                pageSize,
                total,
                items
            );
    }

    public async Task<ChargerDetailResponse> CreateAsync(CreateChargerRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.ChargerCode))
            throw new InvalidOperationException("Mã thiết bị không được rỗng");

        var code = req.ChargerCode.Trim();
        code = code.ToUpperInvariant();

        if (await _chargers.ExistsByCodeAsync(code, ct))
            throw new InvalidOperationException("Mã thiết bị đã tồn tại.");

        if (!await _stations.ExistsByIdAsync(req.StationId, ct))
            throw new InvalidOperationException("Trạm sạc không tồn tại.");


        var charger = new Charger
        {
            Id = Guid.NewGuid(),
            StationId = req.StationId,
            ChargerCode = req.ChargerCode,
            DisplayName = req.DisplayName,
            MaxPowerW = req.MaxPowerW,
            PricePerKwh = req.PricePerKwh,

        };
        await _chargers.AddAsync(charger, ct);
        await _chargers.SaveChangesAsync(ct);

        return new ChargerDetailResponse(
            charger.Id,
            charger.StationId,
            charger.ChargerCode,
            charger.DisplayName,
            charger.Status,
            charger.MaxPowerW,
            charger.PricePerKwh,
            charger.LastSeenAt,
            charger.CreatedAt,
            charger.UpdatedAt
        );
    }

    public async Task<ChargerDetailResponse> UpdateAsync(Guid id, UpdateChargerRequest req, CancellationToken ct)
    {
        var charger = await _chargers.FindByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Thiết bị không tồn tại.");

        //new stationId
        if (req.StationId.HasValue && req.StationId.Value != charger.StationId)
        {
            charger.StationId = req.StationId.Value;
        }

        // new chargerCode
        if (!string.IsNullOrWhiteSpace(req.ChargerCode))
        {
            var newCode = req.ChargerCode.Trim();

            //check duplicate
            if (!newCode.Equals(charger.ChargerCode, StringComparison.OrdinalIgnoreCase))
            {
                if (await _chargers.ExistsByCodeAsync(newCode, ct))
                    throw new InvalidOperationException("Mã thiết bị đã tồn tại.");
                charger.ChargerCode = newCode;
            }
        }

        if (req.DisplayName != null)
            charger.DisplayName = req.DisplayName;

        if (req.MaxPowerW.HasValue)
        {
            charger.MaxPowerW = req.MaxPowerW.Value;
        }

        if (req.PricePerKwh.HasValue)
            charger.PricePerKwh = req.PricePerKwh.Value;

        await _chargers.SaveChangesAsync(ct);

        return new ChargerDetailResponse
        (
            charger.Id,
            charger.StationId,
            charger.ChargerCode,
            charger.DisplayName,
            charger.Status,
            charger.MaxPowerW,
            charger.PricePerKwh,
            charger.LastSeenAt,
            charger.CreatedAt,
            charger.UpdatedAt
        );
    }

    public async Task UpdateStatusAsync(Guid id, UpdateChargerStatusRequest req, CancellationToken ct)
    {
        var charger = await _chargers.FindByIdAsync(id, ct) ??
            throw new InvalidOperationException("Thiết bị không tồn tại.");

        if (charger.Status == req.Status)
            return;

        // Lưu trạng thái mới vào DB TRƯỚC khi publish bất kỳ lệnh nào.
        // Đảm bảo AckAsync đọc được đúng trạng thái để xác định stopReason.
        charger.Status = req.Status;
        charger.UpdatedAt = DateTime.UtcNow;
        await _chargers.SaveChangesAsync(ct);

        // --- Xử lý theo trạng thái mới ---

        if (req.Status is ChargerStatus.FAULT or ChargerStatus.MAINTENANCE)
        {
            // 1. Hủy booking + hoàn tiền cọc + thông báo đẩy cho người dùng
            await _bookingService.HandleChargerFaultAsync(id, req.Status, ct);

            // 2. Force stop phên sạc đang chạy (nếu có)
            //    → Queue STOP command → ESP32 nhận, dừng sạc, gửi ACK
            //    → AckAsync xử lý invoice + SignalR + FCM push
            await _commandService.ForceStopByFaultAsync(id, ct);

            // 3. Yêu cầu ESP32 tắt QR và dừng ping
            await PublishChargerStatusUpdateAsync(charger.ChargerCode, req.Status, ct);
        }
        else if (req.Status is ChargerStatus.AVAILABLE or ChargerStatus.OFFLINE)
        {
            // Thông báo ESP32 hoạt động lại bình thường
            await PublishChargerStatusUpdateAsync(charger.ChargerCode, req.Status, ct);
        }
        // RESERVED: ESP32 vẫn hoạt động bình thường, không cần thông báo riêng
    }

    /// <summary>
    /// Publish trạng thái charger lên topic <c>chargers/{code}/status</c>.
    /// ESP32 dựa vào <c>action</c> để bật/tắt QR display và heartbeat ping.
    /// </summary>
    private Task PublishChargerStatusUpdateAsync(string chargerCode, ChargerStatus status, CancellationToken ct)
    {
        // DISABLE: FAULT / MAINTENANCE  → ESP32 tắt QR, dừng ping
        // ENABLE : AVAILABLE / OFFLINE  → ESP32 bật QR, tiếp tục ping
        var action = status is ChargerStatus.FAULT or ChargerStatus.MAINTENANCE
            ? "DISABLE"
            : "ENABLE";

        var payload = JsonSerializer.Serialize(new
        {
            action,
            status = status.ToString()
        });

        return _mqttPublisher.PublishAsync($"chargers/{chargerCode}/status", payload, ct);
    }

    public async Task SoftDeleteAsync(Guid id, CancellationToken ct)
    {
        var charger = await _chargers.FindByIdAsync(id, ct) ??
            throw new InvalidOperationException("Thiết bị không tồn tại");

        charger.Status = ChargerStatus.OFFLINE;
        await _chargers.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Lấy snapshot giám sát real-time cho tất cả charger (admin).
    /// Một charger được coi là "online" nếu LastSeenAt trong vòng 5 phút gần nhất.
    /// </summary>
    public async Task<IReadOnlyList<ChargerMonitoringItem>> GetMonitoringAsync(CancellationToken ct)
    {
        var onlineThreshold = TimeSpan.FromMinutes(5);
        var now = DateTimeOffset.UtcNow;

        var snapshots = await _chargers.GetMonitoringSnapshotAsync(ct);

        return snapshots.Select(s => new ChargerMonitoringItem(
            Id: s.Id,
            StationId: s.StationId,
            StationName: s.StationName,
            ChargerCode: s.ChargerCode,
            DisplayName: s.DisplayName,
            Status: s.Status,
            MaxPowerW: s.MaxPowerW,
            PricePerKwh: s.PricePerKwh,
            LastSeenAt: s.LastSeenAt,
            IsOnline: s.LastSeenAt.HasValue && (now - s.LastSeenAt.Value) <= onlineThreshold,
            ActiveSession: s.SessionId.HasValue ? new ActiveSessionInfo(
                SessionId: s.SessionId!.Value,
                UserId: s.SessionUserId!.Value,
                State: s.SessionState!.Value,
                StartAt: s.SessionStartAt,
                EnergyKwh: s.SessionEnergyKwh ?? 0m,
                Cost: s.SessionCost ?? 0m
            ) : null,
            LatestTelemetry: s.TelemetryTs.HasValue ? new LatestTelemetryInfo(
                Ts: s.TelemetryTs!.Value,
                Voltage: s.TelemetryVoltage,
                Current: s.TelemetryCurrent,
                PowerW: s.TelemetryPowerW,
                TemperatureC: s.TelemetryTemperatureC
            ) : null
        )).ToList();
    }
}