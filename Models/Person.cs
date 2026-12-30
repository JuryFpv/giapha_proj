using System.ComponentModel.DataAnnotations;

namespace GiaPhaWeb.Models;

/// <summary>
/// Thành viên trong dòng họ (bảng Persons).
/// </summary>
public class Person
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
    [StringLength(150)]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Tên tự / hiệu")]
    public string? OtherName { get; set; }

    [Required]
    [StringLength(10)]
    [Display(Name = "Giới tính")]
    public string Gender { get; set; } = "Nam";

    [Range(1, 100)]
    [Display(Name = "Đời thứ")]
    public int Generation { get; set; } = 1;

    [DataType(DataType.Date)]
    [Display(Name = "Ngày sinh")]
    public DateTime? BirthDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Ngày mất (Dương lịch)")]
    public DateTime? DeathDateSolar { get; set; }

    [Range(1, 30)]
    [Display(Name = "Ngày mất (Âm lịch)")]
    public int? DeathDateLunarDay { get; set; }

    [Range(1, 12)]
    [Display(Name = "Tháng mất (Âm lịch)")]
    public int? DeathDateLunarMonth { get; set; }

    [Display(Name = "Tháng nhuận")]
    public bool IsLeapMonth { get; set; }

    [Display(Name = "Còn sống")]
    public bool IsAlive { get; set; } = true;

    [StringLength(30)]
    [Display(Name = "Điện thoại")]
    public string? Phone { get; set; }

    [StringLength(300)]
    [Display(Name = "Địa chỉ")]
    public string? Address { get; set; }

    [StringLength(300)]
    [Display(Name = "Nơi an nghỉ")]
    public string? BurialPlace { get; set; }

    [Display(Name = "Tiểu sử")]
    public string? Biography { get; set; }

    [StringLength(500)]
    [Display(Name = "Ảnh đại diện")]
    public string? AvatarUrl { get; set; }

    [StringLength(20)]
    [Display(Name = "Mức độ riêng tư")]
    public string PrivacyLevel { get; set; } = "Public";

    /// <summary>
    /// Ghi chú riêng tư - chỉ Admin được xem, bắt buộc ẩn với Guest/chưa đăng nhập.
    /// </summary>
    [Display(Name = "Ghi chú riêng tư")]
    public string? PrivateNotes { get; set; }

    // Administrative-area centre only; never a household/GPS location.
    [StringLength(150)] public string? SettlementProvince { get; set; }
    [StringLength(150)] public string? SettlementDistrict { get; set; }
    [StringLength(150)] public string? SettlementWard { get; set; }
    [StringLength(300)] public string? SettlementFormerName { get; set; }
    [StringLength(30)] public string? SettlementRegion { get; set; }
    public double? SettlementLatitude { get; set; }
    public double? SettlementLongitude { get; set; }
    public bool SettlementConfirmed { get; set; }

    // Navigation properties
    public ICollection<Marriage> MarriagesAsHusband { get; set; } = new List<Marriage>();
    public ICollection<Marriage> MarriagesAsWife { get; set; } = new List<Marriage>();
    public ICollection<ParentChild> ParentChildAsChild { get; set; } = new List<ParentChild>();
    public ICollection<ParentChild> ParentChildAsFather { get; set; } = new List<ParentChild>();
    public ICollection<ParentChild> ParentChildAsMother { get; set; } = new List<ParentChild>();
    public ICollection<MediaFile> MediaFiles { get; set; } = new List<MediaFile>();
}
