using System.ComponentModel.DataAnnotations;

namespace GiaPhaWeb.Models;

public class DashboardBlock
{
    public int Id { get; set; }
    [Required, StringLength(30)] public string Kind { get; set; } = "Summary";
    [Required, StringLength(120)] public string Title { get; set; } = "Tổng quan dòng họ";
    public int SortOrder { get; set; }
    public bool Enabled { get; set; } = true;
    [Required, StringLength(20)] public string ChartType { get; set; } = "Bar";
}
