using Backend.Application.Interfaces;

namespace Backend.Application.Services;

public class ChargingStartGuardService
{
    public const int UnpaidInvoiceLimit = 3;

    private readonly IInvoiceRepository _invoices;
    private readonly IChargingSessionRepository _sessions;
    private readonly IRealtimeNotifier _notifier;

    public ChargingStartGuardService(
        IInvoiceRepository invoices,
        IChargingSessionRepository sessions,
        IRealtimeNotifier notifier)
    {
        _invoices = invoices;
        _sessions = sessions;
        _notifier = notifier;
    }

    public async Task<ChargingStartGuardResult> CheckAsync(
        Guid userId,
        CancellationToken ct,
        Guid? excludedSessionId = null)
    {
        var unpaidInvoiceCount = await _invoices.CountUnpaidByUserAsync(userId, ct);
        if (unpaidInvoiceCount >= UnpaidInvoiceLimit)
        {
            var message = $"Bạn đang có {unpaidInvoiceCount} hóa đơn chưa thanh toán. Vui lòng thanh toán trước khi đặt chỗ hoặc bắt đầu phiên sạc mới.";
            return new ChargingStartGuardResult(true, unpaidInvoiceCount, UnpaidInvoiceLimit, false, message);
        }

        var hasOpenSession = await _sessions.HasOpenSessionByUserAsync(userId, excludedSessionId, ct);
        if (hasOpenSession)
        {
            const string message = "Bạn đang có một phiên sạc chưa kết thúc. Vui lòng hoàn tất phiên hiện tại trước khi đặt chỗ hoặc bắt đầu phiên sạc mới.";
            return new ChargingStartGuardResult(true, unpaidInvoiceCount, UnpaidInvoiceLimit, true, message);
        }

        return new ChargingStartGuardResult(false, unpaidInvoiceCount, UnpaidInvoiceLimit, false, string.Empty);
    }

    public async Task EnsureCanStartAsync(Guid userId, CancellationToken ct, Guid? excludedSessionId = null)
    {
        var result = await CheckAsync(userId, ct, excludedSessionId);
        if (!result.IsBlocked)
        {
            return;
        }

        await NotifyBlockedAsync(userId, result, ct);
        throw new InvalidOperationException(result.Message);
    }

    public Task NotifyBlockedAsync(Guid userId, ChargingStartGuardResult result, CancellationToken ct)
    {
        if (!result.IsBlocked)
        {
            return Task.CompletedTask;
        }

        return _notifier.NotifyChargingStartBlockedAsync(
            userId,
            result.UnpaidInvoiceCount,
            result.UnpaidInvoiceLimit,
            result.Message,
            ct);
    }
}

public record ChargingStartGuardResult(
    bool IsBlocked,
    int UnpaidInvoiceCount,
    int UnpaidInvoiceLimit,
    bool HasOpenSession,
    string Message);
