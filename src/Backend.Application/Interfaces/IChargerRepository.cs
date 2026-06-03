using Backend.Application.DTOs.Chargers;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces;

public interface IChargerRepository
{
    Task<(IReadOnlyList<Charger> chargers, long total)> SearchAsync(
        string? search,
        Guid? stationId,
        ChargerStatus? status,
        int page,
        int pageSize,
        CancellationToken ct
    );

    Task<(IReadOnlyList<Charger> chargers, long total)> GetByStationAsync(
        Guid stationId,
        ChargerStatus? status,
        int page,
        int pageSize,
        CancellationToken ct
    );

    Task<Charger?> FindByIdAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<ChargerStatusSummaryItem>> GetStatusSummaryAsync(CancellationToken ct);

    Task<Charger?> FindByCodeAsync(string chargerCode, CancellationToken ct);

    Task<bool> ExistsByCodeAsync(string chargerCode, CancellationToken ct);

    Task AddAsync(Charger charger, CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);

    /// <summary>
    /// Lấy tất cả charger kèm active session và telemetry mới nhất để hiển thị màn hình giám sát real-time.
    /// </summary>
    Task<IReadOnlyList<ChargerMonitoringSnapshot>> GetMonitoringSnapshotAsync(CancellationToken ct);

    /// <summary>
    /// Lấy tất cả charger (AVAILABLE) kèm thông tin Station (bao gồm tọa độ Lat/Lng).
    /// Dùng để tính trạm gần nhất trên tuyến đường phía Application layer.
    /// </summary>
    Task<IReadOnlyList<Charger>> GetAllAvailableWithStationAsync(CancellationToken ct);

    /// <summary>
    /// Lấy tất cả charger (bất kể trạng thái) kèm thông tin Station (bao gồm tọa độ Lat/Lng).
    /// </summary>
    Task<IReadOnlyList<Charger>> GetAllWithStationAsync(CancellationToken ct);

    /// <summary>
    /// Lấy tất cả charger đang online nhưng đã quá thời gian threshold không gửi heartbeat.
    /// </summary>
    Task<IReadOnlyList<Charger>> GetOfflineChargersAsync(TimeSpan timeoutThreshold, CancellationToken ct);
}