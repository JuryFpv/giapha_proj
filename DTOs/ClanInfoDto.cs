namespace GiaPhaWeb.DTOs;

/// <summary>Nội dung Phả ký &amp; Tộc ước của dòng họ (bảng ClanInfo).</summary>
public class ClanInfoDto
{
    public int? Id { get; set; }
    public string ClanName { get; set; } = "Dòng họ Nguyễn";
    public string? AncestorName { get; set; }
    public string? HomeAddress { get; set; }

    /// <summary>Phả ký (HTML đã được làm sạch).</summary>
    public string? PhaKy { get; set; }

    /// <summary>Tộc ước (HTML đã được làm sạch).</summary>
    public string? TocUoc { get; set; }

    /// <summary>Lịch sử dòng họ (HTML đã được làm sạch).</summary>
    public string? LichSu { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool HasPhaKy => !string.IsNullOrWhiteSpace(PhaKy);
    public bool HasTocUoc => !string.IsNullOrWhiteSpace(TocUoc);
    public bool HasLichSu => !string.IsNullOrWhiteSpace(LichSu);
    public bool HasAnyContent => HasPhaKy || HasTocUoc || HasLichSu;
}

public class ClanInfoUpdateRequest
{
    public string? ClanName { get; set; }
    public string? AncestorName { get; set; }
    public string? HomeAddress { get; set; }
    public string? PhaKy { get; set; }
    public string? TocUoc { get; set; }
    public string? LichSu { get; set; }
}

/// <summary>Dữ liệu truyền cho partial trình soạn thảo văn bản giàu định dạng.</summary>
public class RichTextEditorModel
{
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? Hint { get; set; }
    public string? Placeholder { get; set; }

    /// <summary>HTML đã được làm sạch trước khi hiển thị trong vùng soạn thảo.</summary>
    public string Value { get; set; } = string.Empty;
}
