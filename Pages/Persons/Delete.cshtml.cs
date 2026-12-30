using GiaPhaWeb.DTOs;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GiaPhaWeb.Pages.Persons;

[Authorize(Roles = "Admin")]
public class DeleteModel(IPersonService service, ILogger<DeleteModel> logger) : PageModel
{
    public PersonProfileDto Profile { get; private set; } = new();
    public bool HasChildren => Profile.Person.Children.Count > 0;
    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var profile = await service.GetProfileAsync(id, User, ct);
        if (profile == null) return NotFound();
        Profile = profile;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken ct)
    {
        try
        {
            var result = await service.DeleteAsync(id, User, ct);
            if (result.NotFound) return NotFound();
            if (result.Error == null)
            {
                TempData["StatusMessage"] = "Đã xóa thành viên. Tư liệu được giữ lại trong kho dòng họ.";
                return RedirectToPage("Index");
            }
            ModelState.AddModelError(string.Empty, result.Error);
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Không thể xóa thành viên {PersonId}", id);
            ModelState.AddModelError(string.Empty, "Không thể xóa do dữ liệu liên quan đã thay đổi. Vui lòng kiểm tra các quan hệ và thử lại.");
        }
        return await OnGetAsync(id, ct);
    }
}
