using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GiaPhaWeb.Pages.Persons;

[Authorize(Roles = "Admin")]
public class CreateModel(IPersonService service, ILogger<CreateModel> logger) : PersonFormModel(service, logger)
{
    public async Task OnGetAsync(CancellationToken ct) => await LoadOptionsAsync(null, ct);
    public Task<IActionResult> OnPostAsync(CancellationToken ct) => SaveAsync(null, ct);
}
