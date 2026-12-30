namespace GiaPhaWeb.Services.Interfaces;

/// <summary>Kết quả lưu một tệp vào kho lưu trữ.</summary>
public record StorageSaveResult(string FileName, string RelativePath, string PublicUrl, long SizeBytes);

/// <summary>
/// Trừu tượng nơi lưu trữ tệp tư liệu của dòng họ.
/// Hiện tại dùng <see cref="Implementations.LocalStorageService"/> (ổ đĩa: wwwroot/uploads/{year}/{month}).
/// Khi cần chuyển sang Cloudflare R2 / AWS S3 / Azure Blob chỉ cần tạo lớp triển khai mới cho interface này
/// và đổi đăng ký trong Program.cs mà không sửa nghiệp vụ kho tư liệu.
/// </summary>
public interface IStorageService
{
    /// <summary>
    /// Lưu nội dung tệp vào kho theo năm/tháng của thời điểm tải lên.
    /// </summary>
    /// <param name="content">Luồng nội dung tệp.</param>
    /// <param name="fileExtension">Phần mở rộng kèm dấu chấm (VD: ".jpg").</param>
    /// <param name="uploadedAt">Thời điểm tải lên, dùng để chia thư mục {year}/{month}.</param>
    Task<StorageSaveResult> SaveAsync(
        Stream content,
        string fileExtension,
        DateTime uploadedAt,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Xóa tệp theo đường dẫn công khai (PublicUrl) hoặc khóa tương đối đã lưu. Không lỗi nếu tệp không tồn tại.
    /// </summary>
    Task DeleteAsync(string? publicUrlOrKey, CancellationToken cancellationToken = default);
}
