using System.ComponentModel.DataAnnotations;

namespace GiaPhaWeb.Models;

/// <summary>
/// Quan hệ cha mẹ - con cái (bảng ParentChild).
/// </summary>
public class ParentChild
{
    public int Id { get; set; }

    [Display(Name = "Con")]
    public int ChildId { get; set; }
    public Person? Child { get; set; }

    [Display(Name = "Cha")]
    public int? FatherId { get; set; }
    public Person? Father { get; set; }

    [Display(Name = "Mẹ")]
    public int? MotherId { get; set; }
    public Person? Mother { get; set; }

    /// <summary>
    /// Con ruột, Con nuôi, Con riêng, ...
    /// </summary>
    [StringLength(50)]
    [Display(Name = "Loại quan hệ")]
    public string RelationType { get; set; } = "Con ruột";

    /// <summary>
    /// Con thứ mấy (1 = con trưởng, 2 = con thứ hai, ...).
    /// </summary>
    [Display(Name = "Thứ tự sinh")]
    public int? BirthOrder { get; set; }
}
