using GiaPhaWeb.DTOs;
using GiaPhaWeb.Services.Implementations;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using GiaPhaWeb.Options;
using Microsoft.Extensions.Options;

namespace GiaPhaWeb.Pages;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class IndexModel(IDashboardService dashboard, GoogleMapsSettingsStore maps,
    IClanHistoryService clanHistory, IOptions<HomePageOptions> home) : PageModel
{
    public HomePageOptions Home => home.Value;
    public ClanInfoDto Clan { get; private set; } = new();
    public GoogleMapsOptions GoogleMaps { get; private set; } = new();
    public DashboardDto Dashboard { get; private set; } = new();
    public bool CanSeeLocations => DashboardService.CanSeeLocations(User);
    public Task OnGetAsync(CancellationToken ct) => LoadAsync(ct);
    private async Task LoadAsync(CancellationToken ct)
    {
        Dashboard = await dashboard.GetAsync(User, ct);
        Clan = await clanHistory.GetAsync(ct);
        if (CanSeeLocations) GoogleMaps = await maps.GetAsync(ct);
    }
    public async Task<IActionResult> OnGetMarkersAsync(CancellationToken ct)
    {
        if (!CanSeeLocations) return StatusCode(StatusCodes.Status403Forbidden);
        return new JsonResult(await dashboard.GetMarkersAsync(User, ct));
    }
}
