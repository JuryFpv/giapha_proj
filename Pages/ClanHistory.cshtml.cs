using GiaPhaWeb.DTOs;
using GiaPhaWeb.Helpers;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GiaPhaWeb.Pages;

public class ClanHistoryModel : PageModel
{
    private readonly IClanHistoryService _clanHistoryService;

    public ClanHistoryModel(IClanHistoryService clanHistoryService)
    {
        _clanHistoryService = clanHistoryService;
    }

    public ClanInfoDto Clan { get; private set; } = new();
    public bool IsAdmin { get; private set; }

    /// <summary>HTML đã làm sạch lần cuối trước khi hiển thị (defense in depth).</summary>
    public string SafePhaKy { get; private set; } = string.Empty;
    public string SafeTocUoc { get; private set; } = string.Empty;
    public string SafeLichSu { get; private set; } = string.Empty;

    [TempData]
    public string? SavedMessage { get; set; }

    public async Task OnGetAsync()
    {
        IsAdmin = User.Identity?.IsAuthenticated == true && User.IsInRole("Admin");
        Clan = await _clanHistoryService.GetAsync(HttpContext.RequestAborted);

        SafePhaKy = HtmlSanitizer.Sanitize(Clan.PhaKy);
        SafeTocUoc = HtmlSanitizer.Sanitize(Clan.TocUoc);
        SafeLichSu = HtmlSanitizer.Sanitize(Clan.LichSu);
    }
}
