using Backend.Application.Interfaces;

namespace Backend.Application.Services;

public class ChargingStartGuardService
{
    public const int UnpaidInvoiceLimit = 3;

    private readonly IInvoiceRepository _invoices;
    private readonly IRealtimeNotifier _notifier;

    public ChargingStartGuardService(
        IInvoiceRepository invoices,
        IRealtimeNotifier notifier)
    {
        _invoices = invoices;
        _notifier = notifier;
    }

    public async Task<ChargingStartGuardResult> CheckAsync(Guid userId, CancellationToken ct)
    {
        var unpaidInvoiceCount = await _invoices.CountUnpaidByUserAsync(userId, ct);
        var isBlocked = unpaidInvoiceCount >= UnpaidInvoiceLimit;
        var message = isBlocked
            ? $"Bạn đang có {unpaidInvoiceCount} hóa đơn chưa thanh toán. Vui lòng thanh toán trước khi bắt đầu phiên sạc mới."
            : string.Empty;

        return new ChargingStartGuardResult(isBlocked, unpaidInvoiceCount, UnpaidInvoiceLimit, message);
    }

    public async Task EnsureCanStartAsync(Guid userId, CancellationToken ct)
    {
        var result = await CheckAsync(userId, ct);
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
    string Message);
