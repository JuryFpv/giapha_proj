namespace GiaPhaWeb.Services.Interfaces;

/// <summary>Kết quả tối ưu ảnh: ảnh chính đã resize/nén và ảnh thu nhỏ dùng cho lưới thư viện.</summary>
public record ProcessedImage(
    byte[] ImageBytes,
    string Extension,
    string ContentType,
    byte[] ThumbnailBytes,
    string ThumbnailContentType,
    int Width,
    int Height);

/// <summary>Xử lý ảnh tải lên (resize, nén, tạo ảnh thu nhỏ) bằng SixLabors.ImageSharp.</summary>
public interface IImageProcessor
{
    /// <summary>
    /// Xử lý ảnh từ <paramref name="input"/>; trả về null nếu tệp không phải ảnh hợp lệ
    /// hoặc định dạng không được hỗ trợ.
    /// </summary>
    Task<ProcessedImage?> ProcessAsync(Stream input, string originalExtension, CancellationToken cancellationToken = default);
}
