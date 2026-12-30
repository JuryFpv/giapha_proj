namespace GiaPhaWeb.DTOs;

/// <summary>
/// Kết quả trả về cho trang Cây Phả Hệ (rừng cây nếu có nhiều gốc).
/// </summary>
public class FamilyTreeDto
{
    public List<FamilyTreeNodeDto> Roots { get; set; } = new();
    public int TotalPersons { get; set; }
    public int MaxGeneration { get; set; }
}

/// <summary>
/// Một nhánh trong cây phả hệ. Chỉ chứa thông tin cơ bản để hiển thị thẻ,
/// không chứa dữ liệu nhạy cảm (liên hệ, ngày sinh chi tiết, ghi chú riêng tư).
/// </summary>
public class FamilyTreeNodeDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? OtherName { get; set; }
    public string Gender { get; set; } = string.Empty;
    public int Generation { get; set; }
    public int? BirthYear { get; set; }
    public int? DeathYear { get; set; }
    public bool IsAlive { get; set; }
    public string? AvatarUrl { get; set; }
    public List<SpouseDto> Spouses { get; set; } = new();
    public List<FamilyTreeNodeDto> Children { get; set; } = new();
}

public class SpouseDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public bool IsAlive { get; set; }
    public int? BirthYear { get; set; }
    public int? DeathYear { get; set; }
    public int MarriageOrder { get; set; }
    public string? Note { get; set; }
}

public class ChildSummaryDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public bool IsAlive { get; set; }
    public int? BirthYear { get; set; }
    public int? DeathYear { get; set; }
    public string RelationType { get; set; } = "Con ruột";
    public int? BirthOrder { get; set; }
}

/// <summary>
/// Chi tiết một thành viên cho Modal tiểu sử.
/// Các trường nhạy cảm của người còn sống sẽ được Service ẩn (null) với Guest/chưa đăng nhập.
/// </summary>
public class PersonDetailDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? OtherName { get; set; }
    public string Gender { get; set; } = string.Empty;
    public int Generation { get; set; }
    public bool IsAlive { get; set; }
    public string? AvatarUrl { get; set; }
    public string PrivacyLevel { get; set; } = "Public";

    public int? BirthYear { get; set; }
    public int? DeathYear { get; set; }

    // Các trường nhạy cảm (bị ẩn khi là người còn sống và người xem là Guest/chưa đăng nhập)
    public DateTime? BirthDate { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? PrivateNotes { get; set; }
    public bool SensitiveInfoHidden { get; set; }

    public DateTime? DeathDateSolar { get; set; }
    public int? DeathDateLunarDay { get; set; }
    public int? DeathDateLunarMonth { get; set; }
    public bool IsLeapMonth { get; set; }
    public string? BurialPlace { get; set; }
    public string? Biography { get; set; }

    public List<SpouseDto> Spouses { get; set; } = new();
    public List<ChildSummaryDto> Children { get; set; } = new();
}
