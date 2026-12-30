using System.ComponentModel.DataAnnotations;

namespace GiaPhaWeb.DTOs;

public class PersonListItemDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Gender { get; set; } = "";
    public int Generation { get; set; }
    public bool IsAlive { get; set; }
    public int? BirthYear { get; set; }
    public DateTime? BirthDate { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public bool SensitiveInfoHidden { get; set; }
}

public class PersonListDto
{
    public List<PersonListItemDto> Items { get; set; } = [];
    public List<int> Generations { get; set; } = [];
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int TotalPages { get; set; }
}

public class PersonProfileDto
{
    public PersonDetailDto Person { get; set; } = new();
    public List<PersonRelationDto> Parents { get; set; } = [];
    public List<MediaItemDto> MediaFiles { get; set; } = [];
}

public record PersonRelationDto(int Id, string FullName, string Relation);
public record PersonOptionDto(int Id, string FullName, string Gender, int Generation)
{
    public string Label => $"{FullName} — Đời {Generation} (#{Id})";
}

// Dedicated input model: never bind Person/navigation properties from an HTTP request.
public class PersonEditInput : SettlementInput
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên."), StringLength(150)]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = "";
    [StringLength(150), Display(Name = "Tên tự / hiệu")]
    public string? OtherName { get; set; }
    [Required, RegularExpression("^(Nam|Nữ)$", ErrorMessage = "Giới tính phải là Nam hoặc Nữ.")]
    [Display(Name = "Giới tính")]
    public string Gender { get; set; } = "Nam";
    [Range(1, 100), Display(Name = "Đời thứ")]
    public int Generation { get; set; } = 1;
    [DataType(DataType.Date), Display(Name = "Ngày sinh (Dương lịch)")]
    public DateTime? BirthDate { get; set; }
    [Display(Name = "Còn sống")]
    public bool IsAlive { get; set; } = true;
    [DataType(DataType.Date), Display(Name = "Ngày mất (Dương lịch)")]
    public DateTime? DeathDateSolar { get; set; }
    [Range(1, 30), Display(Name = "Ngày giỗ Âm lịch")]
    public int? DeathDateLunarDay { get; set; }
    [Range(1, 12), Display(Name = "Tháng giỗ Âm lịch")]
    public int? DeathDateLunarMonth { get; set; }
    [Display(Name = "Tháng nhuận")]
    public bool IsLeapMonth { get; set; }
    [StringLength(30), Display(Name = "Điện thoại")]
    public string? Phone { get; set; }
    [StringLength(300), Display(Name = "Địa chỉ")]
    public string? Address { get; set; }
    [StringLength(300), Display(Name = "Nơi an nghỉ")]
    public string? BurialPlace { get; set; }
    [StringLength(100000), Display(Name = "Tiểu sử")]
    public string? Biography { get; set; }
    [StringLength(100000), Display(Name = "Ghi chú riêng tư (chỉ Admin)")]
    public string? PrivateNotes { get; set; }
    [Display(Name = "Cha")]
    public int? FatherId { get; set; }
    [Display(Name = "Mẹ")]
    public int? MotherId { get; set; }
    [Display(Name = "Vợ / Chồng")]
    public int? SpouseId { get; set; }
    [Required, StringLength(50), Display(Name = "Loại quan hệ với cha mẹ")]
    public string RelationType { get; set; } = "Con ruột";
    [Range(1, 1000), Display(Name = "Thứ tự sinh")]
    public int? BirthOrder { get; set; }
    public bool HasAdditionalRelations { get; set; }
}

public record PersonSaveResult(int? Id, string? Error = null, bool NotFound = false);
