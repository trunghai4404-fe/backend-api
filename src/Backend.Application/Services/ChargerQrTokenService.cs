using Microsoft.Extensions.Configuration;
using System.Security.Cryptography;
using System.Text;

namespace Backend.Application.Services;

public record ChargerQrToken(
    string ChargerCode,
    string QrCodeData,
    DateTimeOffset IssuedAt,
    DateTimeOffset ExpiresAt,
    int TtlSeconds
);

public record ChargerQrValidationResult(
    bool IsValid,
    string? ChargerCode,
    string? ErrorMessage
);

public class ChargerQrTokenService
{
    private const string Version = "Q1";
    private const int NonceBytes = 6;
    private const int SignatureBytes = 10;
    private const int DefaultTtlSeconds = 60;
    private const string Base36Alphabet = "0123456789abcdefghijklmnopqrstuvwxyz";

    private readonly string _secretKey;
    private readonly int _ttlSeconds;

    public ChargerQrTokenService(IConfiguration configuration)
    {
        _secretKey = configuration["Booking:QrSecretKey"]
            ?? throw new InvalidOperationException("Booking:QrSecretKey chưa được cấu hình trong appsettings.");

        var configuredTtl = configuration.GetValue<int?>("Booking:QrTokenTtlSeconds") ?? DefaultTtlSeconds;
        _ttlSeconds = Math.Clamp(configuredTtl, 15, 300);
    }

    public ChargerQrToken Generate(string chargerCode)
    {
        if (string.IsNullOrWhiteSpace(chargerCode))
            throw new ArgumentException("ChargerCode không hợp lệ.", nameof(chargerCode));

        var normalizedCode = chargerCode.Trim();
        var issuedAt = DateTimeOffset.UtcNow;
        var expiresAt = issuedAt.AddSeconds(_ttlSeconds);
        var expiresAtRaw = ToBase36(expiresAt.ToUnixTimeSeconds());
        var nonce = Base64UrlEncode(RandomNumberGenerator.GetBytes(NonceBytes));

        var unsignedPayload = string.Join('|',
            Version,
            normalizedCode,
            expiresAtRaw,
            nonce);

        var signature = ComputeSignature(unsignedPayload);
        return new ChargerQrToken(
            normalizedCode,
            $"{unsignedPayload}|{signature}",
            issuedAt,
            expiresAt,
            _ttlSeconds);
    }

    public ChargerQrValidationResult Validate(string qrCodeData)
    {
        if (string.IsNullOrWhiteSpace(qrCodeData))
            return Invalid("Mã QR trống.");

        var parts = qrCodeData.Split('|');
        if (parts.Length != 5)
            return Invalid("Định dạng mã QR không hợp lệ.");

        var version = parts[0];
        var chargerCode = parts[1];
        var expiresAtRaw = parts[2];
        var nonce = parts[3];
        var signature = parts[4];

        if (!version.Equals(Version, StringComparison.Ordinal))
            return Invalid("Phiên bản mã QR không được hỗ trợ.");

        if (string.IsNullOrWhiteSpace(chargerCode) || string.IsNullOrWhiteSpace(nonce))
            return Invalid("Mã QR thiếu thông tin trụ sạc.");

        if (!TryParseBase36(expiresAtRaw, out var expiresAtUnix))
            return Invalid("Thời gian mã QR không hợp lệ.");

        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (nowUnix > expiresAtUnix)
            return Invalid("Mã QR đã hết hạn. Vui lòng chờ trụ sạc làm mới mã.");

        var unsignedPayload = string.Join('|', version, chargerCode, expiresAtRaw, nonce);
        var expectedSignature = ComputeSignature(unsignedPayload);
        if (!FixedTimeEquals(expectedSignature, signature))
            return Invalid("Chữ ký mã QR không hợp lệ.");

        return new ChargerQrValidationResult(true, chargerCode, null);
    }

    private string ComputeSignature(string data)
    {
        var keyBytes = Encoding.UTF8.GetBytes(_secretKey);
        var dataBytes = Encoding.UTF8.GetBytes(data);
        using var hmac = new HMACSHA256(keyBytes);
        var hash = hmac.ComputeHash(dataBytes);
        return Base64UrlEncode(hash[..SignatureBytes]);
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string ToBase36(long value)
    {
        if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
        if (value == 0) return "0";

        Span<char> buffer = stackalloc char[13];
        var index = buffer.Length;
        var current = value;
        while (current > 0)
        {
            buffer[--index] = Base36Alphabet[(int)(current % 36)];
            current /= 36;
        }

        return new string(buffer[index..]);
    }

    private static bool TryParseBase36(string value, out long result)
    {
        result = 0;
        if (string.IsNullOrWhiteSpace(value)) return false;

        try
        {
            foreach (var rawChar in value)
            {
                var c = char.ToLowerInvariant(rawChar);
                var digit = Base36Alphabet.IndexOf(c);
                if (digit < 0) return false;

                checked
                {
                    result = result * 36 + digit;
                }
            }

            return true;
        }
        catch (OverflowException)
        {
            result = 0;
            return false;
        }
    }

    private static bool FixedTimeEquals(string expected, string actual)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(actual);
        return expectedBytes.Length == actualBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    private static ChargerQrValidationResult Invalid(string message) => new(false, null, message);
}
