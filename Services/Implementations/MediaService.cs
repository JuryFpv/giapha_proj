using GiaPhaWeb.Data;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Models;
using GiaPhaWeb.Options;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GiaPhaWeb.Services.Implementations;

/// <summary>
/// Nghiệp vụ Kho Tư Liệu dòng họ:
/// kiểm tra định dạng thật của tệp (chữ ký nhị phân), giới hạn dung lượng theo loại,
/// tối ưu ảnh bằng ImageSharp, lưu qua <see cref="IStorageService"/> và ghi nhận vào bảng MediaFiles.
/// </summary>
public class MediaService : IMediaService
{
    private sealed record FileTypeRule(string MediaType, string SignatureKind, string ContentType);

    private sealed record PersonBrief(int Id, string FullName, int Generation);

    private static readonly Dictionary<string, FileTypeRule> Rules = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = new("Image", "jpeg", "image/jpeg"),
        [".jpeg"] = new("Image", "jpeg", "image/jpeg"),
        [".png"] = new("Image", "png", "image/png"),
        [".webp"] = new("Image", "webp", "image/webp"),
        [".mp3"] = new("Audio", "mp3", "audio/mpeg"),
        [".wav"] = new("Audio", "wav", "audio/wav"),
        [".mp4"] = new("Video", "mp4", "video/mp4"),
        [".pdf"] = new("Document", "pdf", "application/pdf")
    };

    private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly string[] AudioExtensions = { ".mp3", ".wav" };
    private static readonly string[] VideoExtensions = { ".mp4" };
    private static readonly string[] DocumentExtensions = { ".pdf" };

    private readonly ApplicationDbContext _context;
    private readonly IStorageService _storage;
    private readonly IImageProcessor _imageProcessor;
    private readonly MediaStorageOptions _options;
    private readonly ILogger<MediaService> _logger;

    public MediaService(
        ApplicationDbContext context,
        IStorageService storage,
        IImageProcessor imageProcessor,
        IOptions<MediaStorageOptions> options,
        ILogger<MediaService> logger)
    {
        _context = context;
        _storage = storage;
        _imageProcessor = imageProcessor;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<List<MediaItemDto>> GetLibraryAsync(bool includeNonPublic, CancellationToken cancellationToken = default)
    {
        IQueryable<MediaFile> query = _context.MediaFiles.AsNoTracking();
        if (!includeNonPublic)
            query = query.Where(m => m.IsPublic);

        return await query
            .OrderByDescending(m => m.UploadedAt)
            .ThenByDescending(m => m.Id)
            .Select(m => new MediaItemDto
            {
                Id = m.Id,
                Title = m.Title,
                Description = m.Description,
                MediaType = m.MediaType,
                PersonId = m.PersonId,
                PersonName = m.Person != null ? m.Person.FullName : null,
                PersonGeneration = m.Person != null ? m.Person.Generation : (int?)null,
                EventName = m.EventName,
                YearTaken = m.YearTaken,
                IsPublic = m.IsPublic,
                FileUrl = m.FileUrl,
                ThumbnailUrl = m.ThumbnailUrl,
                OriginalFileName = m.OriginalFileName,
                ContentType = m.ContentType,
                FileSizeBytes = m.FileSizeBytes ?? 0,
                UploadedAt = m.UploadedAt,
                UploadedBy = m.UploadedBy
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<MediaPersonOptionDto>> GetPersonOptionsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Persons.AsNoTracking()
            .OrderBy(p => p.Generation)
            .ThenBy(p => p.FullName)
            .Select(p => new MediaPersonOptionDto
            {
                Id = p.Id,
                FullName = p.FullName,
                Generation = p.Generation
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<MediaUploadResult> UploadAsync(
        MediaUploadRequest request,
        string? uploadedBy,
        CancellationToken cancellationToken = default)
    {
        var file = request.File;
        if (file == null || file.Length == 0)
            return MediaUploadResult.Fail("Vui lòng chọn tệp tư liệu cần tải lên.");

        string originalFileName = Path.GetFileName(file.FileName ?? string.Empty).Trim();
        string extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        if (!Rules.TryGetValue(extension, out var rule))
        {
            return MediaUploadResult.Fail(
                "Định dạng tệp không được hỗ trợ. Vui lòng chọn ảnh (JPG, PNG, WebP), ghi âm (MP3, WAV), video (MP4) hoặc tài liệu PDF.");
        }

        long maxSizeMb = GetMaxSizeMb(rule.MediaType);
        long maxSizeBytes = maxSizeMb * 1024L * 1024L;
        if (file.Length > maxSizeBytes)
        {
            return MediaUploadResult.Fail(
                $"Tệp {originalFileName} có dung lượng {FormatSize(file.Length)}, vượt quá giới hạn {maxSizeMb} MB cho {GetTypeLabel(rule.MediaType)}.");
        }

        string? title = NormalizeText(request.Title);
        if (string.IsNullOrWhiteSpace(title))
            title = Path.GetFileNameWithoutExtension(originalFileName).Replace('_', ' ').Replace('-', ' ').Trim();
        if (string.IsNullOrWhiteSpace(title))
            title = "Tư liệu dòng họ";
        if (title.Length > 200)
            return MediaUploadResult.Fail("Tiêu đề tư liệu tối đa 200 ký tự.");

        string? description = NormalizeText(request.Description);
        if (description is { Length: > 1000 })
            return MediaUploadResult.Fail("Mô tả tư liệu tối đa 1.000 ký tự.");

        string? eventName = NormalizeText(request.EventName);
        if (eventName is { Length: > 200 })
            return MediaUploadResult.Fail("Tên sự kiện tối đa 200 ký tự.");

        if (request.YearTaken.HasValue && request.YearTaken.Value is < 1000 or > 2100)
            return MediaUploadResult.Fail("Năm ghi/chụp phải nằm trong khoảng 1000 – 2100.");

        PersonBrief? person = null;
        if (request.PersonId.HasValue)
        {
            var found = await _context.Persons.AsNoTracking()
                .Where(p => p.Id == request.PersonId.Value)
                .Select(p => new { p.Id, p.FullName, p.Generation })
                .FirstOrDefaultAsync(cancellationToken);

            if (found == null)
                return MediaUploadResult.Fail("Thành viên được chọn không tồn tại trong gia phả.");

            person = new PersonBrief(found.Id, found.FullName, found.Generation);
        }

        DateTime uploadedAt = DateTime.Now;
        string? storedBy = NormalizeText(uploadedBy);
        if (storedBy is { Length: > 256 })
            storedBy = storedBy[..256];
        string storedOriginalName = originalFileName.Length > 255 ? originalFileName[..255] : originalFileName;

        var savedUrls = new List<string>();
        MediaFile? entity = null;

        try
        {
            if (rule.MediaType == "Image")
            {
                byte[] rawBytes;
                await using (var buffer = new MemoryStream())
                {
                    await using var source = file.OpenReadStream();
                    if (source.CanSeek) source.Position = 0;
                    await source.CopyToAsync(buffer, cancellationToken);
                    rawBytes = buffer.ToArray();
                }

                if (rawBytes.Length == 0 || !HasValidSignature(rawBytes, rule.SignatureKind))
                    return MediaUploadResult.Fail($"Nội dung tệp {originalFileName} không đúng định dạng ảnh {extension}. Vui lòng chọn đúng tệp ảnh.");

                ProcessedImage? processed;
                await using (var imageStream = new MemoryStream(rawBytes, writable: false))
                {
                    processed = await _imageProcessor.ProcessAsync(imageStream, extension, cancellationToken);
                }

                if (processed == null)
                    return MediaUploadResult.Fail($"Không thể đọc hoặc xử lý ảnh {originalFileName}. Tệp có thể bị hỏng hoặc không đúng định dạng.");

                StorageSaveResult mainSaved;
                await using (var mainStream = new MemoryStream(processed.ImageBytes, writable: false))
                {
                    mainSaved = await _storage.SaveAsync(mainStream, processed.Extension, uploadedAt, cancellationToken);
                }
                savedUrls.Add(mainSaved.PublicUrl);

                StorageSaveResult? thumbnailSaved = null;
                if (processed.ThumbnailBytes.Length > 0)
                {
                    await using var thumbStream = new MemoryStream(processed.ThumbnailBytes, writable: false);
                    thumbnailSaved = await _storage.SaveAsync(thumbStream, processed.Extension, uploadedAt, cancellationToken);
                    savedUrls.Add(thumbnailSaved.PublicUrl);
                }

                entity = new MediaFile
                {
                    PersonId = person?.Id,
                    Title = title,
                    Description = description,
                    EventName = eventName,
                    FileUrl = mainSaved.PublicUrl,
                    ThumbnailUrl = thumbnailSaved?.PublicUrl,
                    MediaType = rule.MediaType,
                    OriginalFileName = storedOriginalName,
                    ContentType = processed.ContentType,
                    FileSizeBytes = mainSaved.SizeBytes,
                    YearTaken = request.YearTaken,
                    IsPublic = request.IsPublic,
                    UploadedAt = uploadedAt,
                    UploadedBy = storedBy
                };
            }
            else
            {
                byte[] header = await ReadHeaderAsync(file, 16, cancellationToken);
                if (!HasValidSignature(header, rule.SignatureKind))
                    return MediaUploadResult.Fail($"Nội dung tệp {originalFileName} không đúng định dạng {GetTypeLabel(rule.MediaType)} ({extension}). Vui lòng chọn đúng tệp.");

                await using var source = file.OpenReadStream();
                if (source.CanSeek) source.Position = 0;
                var saved = await _storage.SaveAsync(source, extension, uploadedAt, cancellationToken);
                savedUrls.Add(saved.PublicUrl);

                entity = new MediaFile
                {
                    PersonId = person?.Id,
                    Title = title,
                    Description = description,
                    EventName = eventName,
                    FileUrl = saved.PublicUrl,
                    ThumbnailUrl = null,
                    MediaType = rule.MediaType,
                    OriginalFileName = storedOriginalName,
                    ContentType = rule.ContentType,
                    FileSizeBytes = saved.SizeBytes,
                    YearTaken = request.YearTaken,
                    IsPublic = request.IsPublic,
                    UploadedAt = uploadedAt,
                    UploadedBy = storedBy
                };
            }

            _context.MediaFiles.Add(entity);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            await CleanupSavedFilesAsync(savedUrls);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lưu tư liệu '{Title}' ({FileName}).", title, originalFileName);
            await CleanupSavedFilesAsync(savedUrls);
            return MediaUploadResult.Fail("Không thể lưu tư liệu lên kho. Vui lòng thử lại sau.");
        }

        _logger.LogInformation(
            "Đã thêm tư liệu #{Id} '{Title}' ({MediaType}, {FileUrl}) do {UploadedBy} tải lên.",
            entity.Id, entity.Title, entity.MediaType, entity.FileUrl, storedBy ?? "?");

        var dto = new MediaItemDto
        {
            Id = entity.Id,
            Title = entity.Title,
            Description = entity.Description,
            MediaType = entity.MediaType,
            PersonId = entity.PersonId,
            PersonName = person?.FullName,
            PersonGeneration = person?.Generation,
            EventName = entity.EventName,
            YearTaken = entity.YearTaken,
            IsPublic = entity.IsPublic,
            FileUrl = entity.FileUrl,
            ThumbnailUrl = entity.ThumbnailUrl,
            OriginalFileName = entity.OriginalFileName,
            ContentType = entity.ContentType,
            FileSizeBytes = entity.FileSizeBytes ?? 0,
            UploadedAt = entity.UploadedAt,
            UploadedBy = entity.UploadedBy
        };

        return MediaUploadResult.Ok(dto);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var item = await _context.MediaFiles.AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new { m.Id, m.FileUrl, m.ThumbnailUrl })
            .FirstOrDefaultAsync(cancellationToken);

        if (item == null)
            return false;

        try
        {
            _context.MediaFiles.Remove(new MediaFile { Id = id });
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }

        await CleanupSavedFilesAsync(new[] { item.FileUrl, item.ThumbnailUrl });
        _logger.LogInformation("Đã xóa tư liệu #{Id} khỏi kho.", id);
        return true;
    }

    private async Task CleanupSavedFilesAsync(IEnumerable<string?> urls)
    {
        foreach (string? url in urls)
        {
            if (string.IsNullOrWhiteSpace(url))
                continue;
            try
            {
                await _storage.DeleteAsync(url);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không dọn được tệp tư liệu {Url}.", url);
            }
        }
    }

    /// <summary>Danh sách định dạng được phép.</summary>
    public static IReadOnlyList<string> AllExtensions { get; } =
        ImageExtensions.Concat(AudioExtensions).Concat(VideoExtensions).Concat(DocumentExtensions).ToArray();

    private long GetMaxSizeMb(string mediaType) => mediaType switch
    {
        "Image" => Math.Max(1, _options.MaxImageSizeMb),
        "Audio" => Math.Max(1, _options.MaxAudioSizeMb),
        "Video" => Math.Max(1, _options.MaxVideoSizeMb),
        _ => Math.Max(1, _options.MaxDocumentSizeMb)
    };

    private static string GetTypeLabel(string mediaType) => mediaType switch
    {
        "Image" => "hình ảnh",
        "Audio" => "ghi âm",
        "Video" => "video",
        _ => "tài liệu PDF"
    };

    private static string? NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return value.Trim();
    }

    private static string FormatSize(long bytes)
    {
        const double kb = 1024d;
        const double mb = 1024d * 1024d;
        if (bytes >= mb) return $"{bytes / mb:0.##} MB";
        return $"{Math.Max(1d, bytes / kb):0.#} KB";
    }

    private static async Task<byte[]> ReadHeaderAsync(IFormFile file, int count, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[count];
        await using var stream = file.OpenReadStream();
        if (stream.CanSeek) stream.Position = 0;

        int total = 0;
        while (total < count)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(total, count - total), cancellationToken);
            if (read == 0)
                break;
            total += read;
        }

        return total == count ? buffer : buffer[..total];
    }

    /// <summary>
    /// Kiểm tra "chữ ký" (magic bytes) của tệp để không tin vào phần mở rộng hoặc Content-Type do trình duyệt gửi.
    /// </summary>
    private static bool HasValidSignature(byte[] h, string kind) => kind switch
    {
        "jpeg" => h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
        "png" => h.Length >= 8
                 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47
                 && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A,
        "webp" => h.Length >= 12
                  && h[0] == (byte)'R' && h[1] == (byte)'I' && h[2] == (byte)'F' && h[3] == (byte)'F'
                  && h[8] == (byte)'W' && h[9] == (byte)'E' && h[10] == (byte)'B' && h[11] == (byte)'P',
        "mp3" => (h.Length >= 3 && h[0] == (byte)'I' && h[1] == (byte)'D' && h[2] == (byte)'3')
                 || (h.Length >= 2 && h[0] == 0xFF && (h[1] & 0xE0) == 0xE0),
        "wav" => h.Length >= 12
                 && h[0] == (byte)'R' && h[1] == (byte)'I' && h[2] == (byte)'F' && h[3] == (byte)'F'
                 && h[8] == (byte)'W' && h[9] == (byte)'A' && h[10] == (byte)'V' && h[11] == (byte)'E',
        "mp4" => h.Length >= 8
                 && h[4] == (byte)'f' && h[5] == (byte)'t' && h[6] == (byte)'y' && h[7] == (byte)'p',
        "pdf" => h.Length >= 5
                 && h[0] == (byte)'%' && h[1] == (byte)'P' && h[2] == (byte)'D' && h[3] == (byte)'F' && h[4] == (byte)'-',
        _ => false
    };
}
