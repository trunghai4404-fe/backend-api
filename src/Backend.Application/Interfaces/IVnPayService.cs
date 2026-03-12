using Backend.Application.DTOs.Payment;
using Backend.Domain.Entities;

namespace Backend.Application.Interfaces;

public interface IVnPayService
{
    string CreatePaymentUrl(PaymentTransaction transaction, string clientIpAddress);
    Task<VnPayIpnResponse> ProcessIpnAsync(IEnumerable<KeyValuePair<string, string>> query, CancellationToken ct);
}
