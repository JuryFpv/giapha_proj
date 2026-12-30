using GiaPhaWeb.DTOs;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GiaPhaWeb.Pages.Persons;

public class IndexModel(IPersonService service) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int? Generation { get; set; }
    [BindProperty(SupportsGet = true)] public bool? IsAlive { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    [TempData] public string? StatusMessage { get; set; }
    public PersonListDto Result { get; private set; } = new();
    public bool IsAdmin => User.Identity?.IsAuthenticated == true && User.IsInRole("Admin");

    public async Task OnGetAsync(CancellationToken ct)
    {
        Result = await service.ListAsync(User, Search, Generation, IsAlive, PageNumber, ct);
        PageNumber = Result.PageNumber;
    }
}
