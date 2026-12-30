using System.ComponentModel.DataAnnotations;

namespace GiaPhaWeb.Models;

/// <summary>
/// Thông tin chung của dòng họ: Phả ký, Tộc ước, Lịch sử (bảng ClanInfo).
/// </summary>
public class ClanInfo
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    [Display(Name = "Tên dòng họ")]
    public string ClanName { get; set; } = "Dòng họ Nguyễn";

    [StringLength(200)]
    [Display(Name = "Thủy tổ")]
    public string? AncestorName { get; set; }

    [StringLength(300)]
    [Display(Name = "Địa chỉ từ đường / quê quán")]
    public string? HomeAddress { get; set; }

    /// <summary>
    /// Phả ký: lời giới thiệu, nguồn gốc dòng họ.
    /// </summary>
    [Display(Name = "Phả ký")]
    public string? PhaKy { get; set; }

    /// <summary>
    /// Tộc ước: các quy định, nề nếp của dòng họ.
    /// </summary>
    [Display(Name = "Tộc ước")]
    public string? TocUoc { get; set; }

    /// <summary>
    /// Lịch sử hình thành và phát triển của dòng họ.
    /// </summary>
    [Display(Name = "Lịch sử dòng họ")]
    public string? LichSu { get; set; }

    [Display(Name = "Cập nhật lần cuối")]
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
