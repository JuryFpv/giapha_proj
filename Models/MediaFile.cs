using System.ComponentModel.DataAnnotations;

namespace GiaPhaWeb.Models;

/// <summary>
/// Tư liệu hình ảnh, âm thanh, video, tài liệu gắn với thành viên hoặc dòng họ (bảng MediaFiles).
/// </summary>
public class MediaFile
{
    public int Id { get; set; }

    /// <summary>
    /// Null nếu tư liệu dùng chung cho cả dòng họ.
    /// </summary>
    [Display(Name = "Thành viên")]
    public int? PersonId { get; set; }
    public Person? Person { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề tư liệu")]
    [StringLength(200)]
    [Display(Name = "Tiêu đề")]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    /// <summary>
    /// Sự kiện / dịp gắn với tư liệu (VD: Giỗ tổ 2026, Lễ cưới, Tết đoàn viên...).
    /// </summary>
    [StringLength(200)]
    [Display(Name = "Sự kiện / dịp")]
    public string? EventName { get; set; }

    [Required]
    [StringLength(500)]
    [Display(Name = "Đường dẫn tệp")]
    public string FileUrl { get; set; } = string.Empty;

    /// <summary>
    /// Đường dẫn ảnh thu nhỏ (chỉ có với tư liệu hình ảnh) dùng để tải lưới thư viện nhanh hơn.
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Ảnh thu nhỏ")]
    public string? ThumbnailUrl { get; set; }

    /// <summary>
    /// Image, Audio, Video, Document.
    /// </summary>
    [Required]
    [StringLength(20)]
    [Display(Name = "Loại tư liệu")]
    public string MediaType { get; set; } = "Image";

    [StringLength(255)]
    [Display(Name = "Tên tệp gốc")]
    public string? OriginalFileName { get; set; }

    [StringLength(100)]
    [Display(Name = "Kiểu nội dung")]
    public string? ContentType { get; set; }

    [Display(Name = "Dung lượng (bytes)")]
    public long? FileSizeBytes { get; set; }

    [Display(Name = "Năm chụp / ghi")]
    public int? YearTaken { get; set; }

    [Display(Name = "Công khai")]
    public bool IsPublic { get; set; } = true;

    [Display(Name = "Thời điểm tải lên")]
    public DateTime UploadedAt { get; set; } = DateTime.Now;

    [StringLength(256)]
    [Display(Name = "Người tải lên")]
    public string? UploadedBy { get; set; }
}
