using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Backend.Infrastructure.Payment.VnPay;

public class VnPayLibrary
{
    private readonly SortedList<string, string> _requestData = new SortedList<string, string>(new VnPayCompare());
    private readonly SortedList<string, string> _responseData = new SortedList<string, string>(new VnPayCompare());

    public void AddRequestData(string key, string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            _requestData.Add(key, value);
        }
    }

    public void AddResponseData(string key, string value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            _responseData.Add(key, value);
        }
    }

    public string GetResponseData(string key)
    {
        return _responseData.TryGetValue(key, out var retValue) ? retValue : string.Empty;
    }

    public string CreateRequestUrl(string baseUrl, string vnp_HashSecret)
    {
        var data = new StringBuilder();
        foreach (var (key, value) in _requestData)
        {
            if (!string.IsNullOrEmpty(value))
            {
                data.Append(WebUtility.UrlEncode(key) + "=" + WebUtility.UrlEncode(value) + "&");
            }
        }

        var querystring = data.ToString();
        querystring = querystring.Substring(0, querystring.Length - 1);
        var vnp_SecureHash = HmacSHA512(vnp_HashSecret, querystring);
        return baseUrl + "?" + querystring + "&vnp_SecureHash=" + vnp_SecureHash;
    }

    public bool ValidateSignature(string inputHash, string secretKey)
    {
        if (string.IsNullOrWhiteSpace(inputHash) || string.IsNullOrWhiteSpace(secretKey))
        {
            return false;
        }

        var data = new StringBuilder();
        foreach (var (key, value) in _responseData)
        {
            if (key != "vnp_SecureHash" && key != "vnp_SecureHashType" && !string.IsNullOrEmpty(value))
            {
                data.Append(WebUtility.UrlEncode(key) + "=" + WebUtility.UrlEncode(value) + "&");
            }
        }

        var querystring = data.ToString();
        if (querystring.Length == 0)
        {
            return false;
        }

        querystring = querystring.Substring(0, querystring.Length - 1);
        var checkSum = HmacSHA512(secretKey, querystring);

        return checkSum.Equals(inputHash, StringComparison.InvariantCultureIgnoreCase);
    }

    public void BindResponseData(IEnumerable<KeyValuePair<string, string>> query)
    {
        foreach (var kvp in query)
        {
            var key = kvp.Key;
            var value = kvp.Value;
            if (!string.IsNullOrEmpty(key) && key.StartsWith("vnp_"))
            {
                AddResponseData(key, value);
            }
        }
    }

    private static string HmacSHA512(string key, string inputData)
    {
        var hash = new StringBuilder();
        byte[] keyBytes = Encoding.UTF8.GetBytes(key);
        byte[] inputBytes = Encoding.UTF8.GetBytes(inputData);
        using (var hmac = new HMACSHA512(keyBytes))
        {
            byte[] hashValue = hmac.ComputeHash(inputBytes);
            foreach (var theByte in hashValue)
            {
                hash.Append(theByte.ToString("x2"));
            }
        }
        return hash.ToString();
    }
}

public class VnPayCompare : IComparer<string>
{
    public int Compare(string? x, string? y)
    {
        if (x == y) return 0;
        if (x == null) return -1;
        if (y == null) return 1;
        var vnpCompare = CompareInfo.GetCompareInfo("en-US");
        return vnpCompare.Compare(x, y, CompareOptions.Ordinal);
    }
}
