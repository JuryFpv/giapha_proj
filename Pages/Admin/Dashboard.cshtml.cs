using GiaPhaWeb.DTOs;
using GiaPhaWeb.Models;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GiaPhaWeb.Pages.Admin;

[Authorize(Roles = "Admin")]
public class DashboardModel(IDashboardService dashboard) : PageModel
{
    [BindProperty] public DashboardBlockInput Input { get; set; } = new();
    public List<DashboardBlock> Blocks { get; private set; } = [];
    [TempData] public string? StatusMessage { get; set; }
    public async Task<IActionResult> OnGetAsync(int? edit, CancellationToken ct)
    {
        Blocks = await dashboard.GetBlocksAsync(User, ct);
        if (edit.HasValue)
        {
            var b = Blocks.SingleOrDefault(b => b.Id == edit);
            if (b == null) return NotFound();
            Input = new() { Id = b.Id, Title = b.Title, Kind = b.Kind, SortOrder = b.SortOrder, Enabled = b.Enabled, ChartType = b.ChartType };
        }
        return Page();
    }
    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid) { Blocks = await dashboard.GetBlocksAsync(User, ct); return Page(); }
        if (!await dashboard.SaveBlockAsync(Input, User, ct)) return NotFound();
        StatusMessage = "Đã lưu cấu hình dashboard dùng chung.";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken ct)
    {
        if (!await dashboard.DeleteBlockAsync(id, User, ct)) return NotFound();
        StatusMessage = "Đã gỡ khối hiển thị; dữ liệu gia phả không thay đổi.";
        return RedirectToPage();
    }
}
