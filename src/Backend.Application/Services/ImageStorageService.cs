using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Backend.Application.Services;

public class ImageStorageService
{
    private static readonly string[] PermittedExtensions = [".png", ".jpg", ".jpeg", ".webp", ".gif"];
    private const long MaxFileSize = 5 * 1024 * 1024;

    private readonly IWebHostEnvironment _env;
    private readonly string _baseUrl;

    public ImageStorageService(IWebHostEnvironment env, IConfiguration config)
    {
        _env = env;
        _baseUrl = (config["BaseUrl"] ?? "http://localhost:5178").TrimEnd('/');
    }

    public async Task<string> UploadImageAsync(
        IFormFile file,
        string subFolder,
        string fileNamePrefix,
        CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            throw new ArgumentException("Vui lòng chọn ảnh hợp lệ.");

        if (file.Length > MaxFileSize)
            throw new ArgumentException("Kích thước ảnh tối đa là 5MB.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension) || !PermittedExtensions.Contains(extension))
            throw new ArgumentException("Chỉ chấp nhận định dạng ảnh: png, jpg, jpeg, webp, gif.");

        var normalizedSubFolder = NormalizeSubFolder(subFolder);
        var folder = Path.Combine(GetImageRoot(), Path.Combine(normalizedSubFolder.Split('/')));
        Directory.CreateDirectory(folder);

        var safePrefix = SanitizeFileNamePrefix(fileNamePrefix);
        var fileName = $"{safePrefix}-{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(folder, fileName);

        await using (var stream = new FileStream(filePath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream, ct);
        }

        return $"{_baseUrl}/images/{normalizedSubFolder}/{fileName}";
    }

    public Task DeleteImageByUrlAsync(string? imageUrl, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return Task.CompletedTask;
        }

        var relativePath = TryGetLocalImagePath(imageUrl);
        if (relativePath == null)
        {
            return Task.CompletedTask;
        }

        var imageRoot = GetImageRoot();
        var fullPath = Path.GetFullPath(Path.Combine(imageRoot, relativePath));
        var rootPath = Path.GetFullPath(imageRoot);

        if (!fullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
        {
            return Task.CompletedTask;
        }

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string GetImageRoot()
    {
        var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        return Path.Combine(webRoot, "images");
    }

    private static string NormalizeSubFolder(string subFolder)
    {
        var normalized = subFolder.Replace('\\', '/').Trim('/');
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Split('/').Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Thư mục lưu ảnh không hợp lệ.");

        return normalized;
    }

    private static string SanitizeFileNamePrefix(string prefix)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(prefix.Select(ch => invalidChars.Contains(ch) ? '-' : ch).ToArray()).Trim('-', ' ');
        return string.IsNullOrWhiteSpace(sanitized) ? "image" : sanitized;
    }

    private static string? TryGetLocalImagePath(string imageUrl)
    {
        string path;
        if (Uri.TryCreate(imageUrl, UriKind.Absolute, out var absoluteUri))
        {
            path = absoluteUri.AbsolutePath;
        }
        else
        {
            path = imageUrl;
        }

        path = Uri.UnescapeDataString(path).Replace('\\', '/').TrimStart('/');
        const string prefix = "images/";
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return path[prefix.Length..].Replace('/', Path.DirectorySeparatorChar);
    }
}
