using System.ComponentModel.DataAnnotations;

namespace GiaPhaWeb.Models;

/// <summary>
/// Quan hệ hôn nhân giữa hai thành viên (bảng Marriages).
/// </summary>
public class Marriage
{
    public int Id { get; set; }

    [Display(Name = "Chồng")]
    public int HusbandId { get; set; }
    public Person? Husband { get; set; }

    [Display(Name = "Vợ")]
    public int WifeId { get; set; }
    public Person? Wife { get; set; }

    /// <summary>
    /// Thứ tự kết hôn: 1 = Chính thất, 2 = Kế thất, ...
    /// </summary>
    [Range(1, 20)]
    [Display(Name = "Lần kết hôn")]
    public int MarriageOrder { get; set; } = 1;

    [DataType(DataType.Date)]
    [Display(Name = "Ngày kết hôn")]
    public DateTime? MarriageDate { get; set; }

    [StringLength(500)]
    [Display(Name = "Ghi chú")]
    public string? Note { get; set; }
}
