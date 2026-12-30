using GiaPhaWeb.DTOs;

namespace GiaPhaWeb.Services.Interfaces;

/// <summary>Nghiệp vụ Kho Tư Liệu &amp; Văn Hóa dòng họ (ảnh, ghi âm, video, tài liệu PDF).</summary>
public interface IMediaService
{
    /// <summary>
    /// Danh sách tư liệu, mới nhất trước.
    /// </summary>
    /// <param name="includeNonPublic">
    /// true với Admin/Member đã đăng nhập (xem cả tư liệu nội bộ);
    /// false với khách vãng lai/Guest (chỉ xem tư liệu công khai).
    /// </param>
    Task<List<MediaItemDto>> GetLibraryAsync(bool includeNonPublic, CancellationToken cancellationToken = default);

    /// <summary>Danh sách thành viên để gắn tư liệu (chỉ gồm id, họ tên, đời - không có thông tin nhạy cảm).</summary>
    Task<List<MediaPersonOptionDto>> GetPersonOptionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Kiểm tra, tối ưu (nếu là ảnh), lưu tệp qua <see cref="IStorageService"/> và ghi nhận vào CSDL.</summary>
    Task<MediaUploadResult> UploadAsync(MediaUploadRequest request, string? uploadedBy, CancellationToken cancellationToken = default);

    /// <summary>Xóa tư liệu khỏi CSDL và xóa tệp lưu trữ (best-effort). Trả về false nếu không tìm thấy.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
