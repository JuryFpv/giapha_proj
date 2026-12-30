using System.ComponentModel.DataAnnotations;
using GiaPhaWeb.Models;

namespace GiaPhaWeb.DTOs;

public record DashboardCount(string Label, int Count);
public record SettlementMarker(int PersonId, string Name, string Area, double Latitude, double Longitude);
public class DashboardDto
{
    public List<DashboardBlock> Blocks { get; set; } = [];
    public int Population { get; set; }
    public int Generations { get; set; }
    public int Alive { get; set; }
    public int MediaCount { get; set; }
    public int Located { get; set; }
    public List<DashboardCount> Regions { get; set; } = [];
    public List<DashboardCount> Provinces { get; set; } = [];
    public List<DashboardCount> Districts { get; set; } = [];
    public List<DashboardCount> GenerationCounts { get; set; } = [];
    public List<DashboardCount> MediaTypes { get; set; } = [];
    public List<DeathAnniversaryOccurrenceDto> Anniversaries { get; set; } = [];
    public List<MediaItemDto> Media { get; set; } = [];
}

public record DashboardPieDto(string Title, string Metric, string Unit, List<DashboardCount> Items);

public class DashboardBlockInput
{
    public int? Id { get; set; }
    [Required, RegularExpression("^(Summary|Regions|Provinces|Map|Anniversaries|Media)$")]
    public string Kind { get; set; } = "Summary";
    [Required, StringLength(120), Display(Name = "Tiêu đề")]
    public string Title { get; set; } = "Khối mới";
    [Range(0, 10000), Display(Name = "Thứ tự")]
    public int SortOrder { get; set; } = 10;
    [Display(Name = "Hiển thị")] public bool Enabled { get; set; } = true;
    [Required, RegularExpression("^(Bar|Table)$")]
    public string ChartType { get; set; } = "Bar";
}
