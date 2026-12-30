using Microsoft.AspNetCore.Http;

namespace GiaPhaWeb.DTOs;

/// <summary>
/// Một tư liệu trong Kho Tư Liệu dòng họ (ảnh, ghi âm, video, tài liệu PDF).
/// </summary>
public class MediaItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Image, Audio, Video hoặc Document.</summary>
    public string MediaType { get; set; } = "Image";

    public int? PersonId { get; set; }
    public string? PersonName { get; set; }
    public int? PersonGeneration { get; set; }

    public string? EventName { get; set; }
    public int? YearTaken { get; set; }
    public bool IsPublic { get; set; }

    public string FileUrl { get; set; } = string.Empty;
    public string? ThumbnailUrl { get; set; }
    public string? OriginalFileName { get; set; }
    public string? ContentType { get; set; }
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
    public string? UploadedBy { get; set; }

    public bool IsImage => string.Equals(MediaType, "Image", StringComparison.OrdinalIgnoreCase);
    public bool IsAudio => string.Equals(MediaType, "Audio", StringComparison.OrdinalIgnoreCase);
    public bool IsVideo => string.Equals(MediaType, "Video", StringComparison.OrdinalIgnoreCase);
    public bool IsDocument => string.Equals(MediaType, "Document", StringComparison.OrdinalIgnoreCase);

    public string ThumbnailOrFileUrl => !string.IsNullOrWhiteSpace(ThumbnailUrl) ? ThumbnailUrl! : FileUrl;

    public string MediaTypeLabel => MediaType switch
    {
        "Image" => "Hình ảnh",
        "Audio" => "Ghi âm",
        "Video" => "Video",
        "Document" => "Tài liệu",
        _ => MediaType
    };

    /// <summary>Nhãn hiển thị người/dịp gắn với tư liệu.</summary>
    public string OwnerLabel
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(PersonName))
                return PersonName!;
            return !string.IsNullOrWhiteSpace(EventName) ? EventName! : "Dòng họ";
        }
    }

    public string FileSizeText
    {
        get
        {
            if (FileSizeBytes <= 0)
                return string.Empty;
            const double kb = 1024d;
            const double mb = 1024d * 1024d;
            if (FileSizeBytes >= mb)
                return $"{FileSizeBytes / mb:0.#} MB";
            return $"{Math.Max(1d, FileSizeBytes / kb):0} KB";
        }
    }
}

public class MediaPersonOptionDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int Generation { get; set; }
    public string Label => $"Đời {Generation} – {FullName}";
}

/// <summary>Yêu cầu tải tư liệu lên kho.</summary>
public class MediaUploadRequest
{
    public IFormFile? File { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? EventName { get; set; }
    public int? PersonId { get; set; }
    public int? YearTaken { get; set; }
    public bool IsPublic { get; set; } = true;
}

public class MediaUploadResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public MediaItemDto? Item { get; init; }

    public static MediaUploadResult Fail(string message) => new() { Success = false, ErrorMessage = message };
    public static MediaUploadResult Ok(MediaItemDto item) => new() { Success = true, Item = item };
}
