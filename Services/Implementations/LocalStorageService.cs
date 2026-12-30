using System.Globalization;
using GiaPhaWeb.Options;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace GiaPhaWeb.Services.Implementations;

/// <summary>
/// Lưu tệp tư liệu trên ổ đĩa cục bộ theo cấu trúc: wwwroot/uploads/{year}/{month}/{guid}{ext}.
/// Tên tệp được sinh ngẫu nhiên (GUID) để tránh trùng lặp và không phụ thuộc tên tệp người dùng tải lên.
/// </summary>
public class LocalStorageService : IStorageService
{
    private readonly IWebHostEnvironment _environment;
    private readonly MediaStorageOptions _options;
    private readonly ILogger<LocalStorageService> _logger;

    public LocalStorageService(
        IWebHostEnvironment environment,
        IOptions<MediaStorageOptions> options,
        ILogger<LocalStorageService> logger)
    {
        _environment = environment;
        _options = options.Value;
        _logger = logger;
    }

    private string WebRoot => string.IsNullOrWhiteSpace(_environment.WebRootPath)
        ? Path.Combine(_environment.ContentRootPath, "wwwroot")
        : _environment.WebRootPath;

    private string UploadsRoot => Path.Combine(WebRoot, "uploads");

    private string RequestPrefix
    {
        get
        {
            string raw = string.IsNullOrWhiteSpace(_options.UploadRequestPath) ? "/uploads" : _options.UploadRequestPath;
            return "/" + raw.Trim('/');
        }
    }

    public async Task<StorageSaveResult> SaveAsync(
        Stream content,
        string fileExtension,
        DateTime uploadedAt,
        CancellationToken cancellationToken = default)
    {
        string extension = NormalizeExtension(fileExtension);
        string year = uploadedAt.ToString("yyyy", CultureInfo.InvariantCulture);
        string month = uploadedAt.ToString("MM", CultureInfo.InvariantCulture);
        string fileName = $"{Guid.NewGuid():N}{extension}";

        string directory = Path.Combine(UploadsRoot, year, month);
        Directory.CreateDirectory(directory);

        string fullPath = Path.Combine(directory, fileName);
        long sizeBytes;

        await using (var target = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await content.CopyToAsync(target, cancellationToken);
            await target.FlushAsync(cancellationToken);
            sizeBytes = target.Length;
        }

        string relativePath = $"uploads/{year}/{month}/{fileName}";
        string publicUrl = $"{RequestPrefix}/{year}/{month}/{fileName}";

        _logger.LogInformation("Đã lưu tệp tư liệu {PublicUrl} ({SizeBytes} bytes).", publicUrl, sizeBytes);

        return new StorageSaveResult(fileName, relativePath, publicUrl, sizeBytes);
    }

    public Task DeleteAsync(string? publicUrlOrKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(publicUrlOrKey))
            return Task.CompletedTask;

        string key = publicUrlOrKey.Trim();
        string prefix = RequestPrefix + "/";

        if (!key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            // Chấp nhận cả khóa tương đối dạng "uploads/2026/12/abc.jpg"
            if (key.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
                key = RequestPrefix + "/" + key["uploads/".Length..];
            else
                return Task.CompletedTask;
        }

        string relative = key[prefix.Length..];
        string uploadsRootFull = Path.GetFullPath(UploadsRoot);
        string uploadsRootWithSeparator = uploadsRootFull.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string fullPath = Path.GetFullPath(Path.Combine(UploadsRoot, relative.Replace('/', Path.DirectorySeparatorChar)));

        // Chặn path traversal: tệp cần xóa bắt buộc nằm trong thư mục wwwroot/uploads
        if (!fullPath.StartsWith(uploadsRootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Từ chối xóa tệp nằm ngoài thư mục uploads: {Key}", publicUrlOrKey);
            return Task.CompletedTask;
        }

        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                _logger.LogInformation("Đã xóa tệp tư liệu {PublicUrl}.", publicUrlOrKey);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Không xóa được tệp tư liệu {PublicUrl}.", publicUrlOrKey);
        }

        return Task.CompletedTask;
    }

    private static string NormalizeExtension(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return string.Empty;

        string ext = extension.Trim().ToLowerInvariant();
        if (!ext.StartsWith('.'))
            ext = "." + ext;

        foreach (char ch in ext)
        {
            if (!char.IsLetterOrDigit(ch) && ch != '.')
                return string.Empty;
        }

        return ext;
    }
}
