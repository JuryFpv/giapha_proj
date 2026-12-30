using GiaPhaWeb.DTOs;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GiaPhaWeb.Pages.Persons;

public class DetailsModel(IPersonService service) : PageModel
{
    public PersonProfileDto Profile { get; private set; } = new();
    [TempData] public string? StatusMessage { get; set; }
    public bool IsAdmin => User.Identity?.IsAuthenticated == true && User.IsInRole("Admin");
    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var profile = await service.GetProfileAsync(id, User, ct);
        if (profile == null) return NotFound();
        Profile = profile;
        return Page();
    }
}
