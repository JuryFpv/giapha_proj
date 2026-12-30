namespace GiaPhaWeb.Options;

/// <summary>
/// Cấu hình kho tư liệu (section "MediaStorage" trong appsettings.json):
/// giới hạn dung lượng từng loại tệp, kích thước ảnh sau khi tối ưu và đường dẫn lưu trữ.
/// </summary>
public class MediaStorageOptions
{
    public const string SectionName = "MediaStorage";

    /// <summary>
    /// Giới hạn kích thước toàn bộ request tải lên (mặc định 360 MB, đủ cho video tối đa 300 MB).
    /// </summary>
    public const long MaxRequestSizeBytes = 360L * 1024 * 1024;

    /// <summary>Tiền tố đường dẫn công khai của tệp tải lên (LocalStorageService lưu dưới wwwroot/uploads).</summary>
    public string UploadRequestPath { get; set; } = "/uploads";

    public long MaxImageSizeMb { get; set; } = 20;
    public long MaxAudioSizeMb { get; set; } = 80;
    public long MaxVideoSizeMb { get; set; } = 300;
    public long MaxDocumentSizeMb { get; set; } = 60;

    /// <summary>Cạnh dài nhất của ảnh sau khi resize (px).</summary>
    public int ImageMaxDimension { get; set; } = 1600;

    /// <summary>Chất lượng nén ảnh JPEG/WebP (1-100).</summary>
    public int ImageQuality { get; set; } = 82;

    /// <summary>Cạnh dài nhất của ảnh thu nhỏ dùng trong lưới thư viện (px).</summary>
    public int ThumbnailMaxDimension { get; set; } = 480;
}
