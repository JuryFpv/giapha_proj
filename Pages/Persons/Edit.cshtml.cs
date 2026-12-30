using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GiaPhaWeb.Pages.Persons;

[Authorize(Roles = "Admin")]
public class EditModel(IPersonService service, IPersonAvatarService avatars, ILogger<EditModel> logger) : PersonFormModel(service, logger)
{
    [BindProperty] public IFormFile? AvatarFile { get; set; }
    [BindProperty] public bool RemoveAvatar { get; set; }
    public string? CurrentAvatarUrl { get; private set; }
    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        var input = await Service.GetEditAsync(id, User, ct);
        if (input == null) return NotFound();
        Input = input;
        CurrentAvatarUrl = (await Service.GetProfileAsync(id, User, ct))?.Person.AvatarUrl;
        await LoadOptionsAsync(id, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken ct)
    {
        var result = await SaveAsync(id, ct);
        if (result is PageResult) CurrentAvatarUrl = (await Service.GetProfileAsync(id, User, ct))?.Person.AvatarUrl;
        return result;
    }

    public async Task<IActionResult> OnPostAvatarAsync(int id, CancellationToken ct)
    {
        // The avatar form is deliberately independent of the personal-details form.
        ModelState.Clear();
        try
        {
            var result = await avatars.UpdateAsync(id, AvatarFile, RemoveAvatar, User, ct);
            if (result.NotFound) return NotFound();
            if (result.Error == null)
            {
                TempData["StatusMessage"] = RemoveAvatar ? "Đã chuyển sang ảnh đại diện mặc định." : "Đã cập nhật ảnh đại diện.";
                return RedirectToPage(new { id });
            }
            ModelState.AddModelError(string.Empty, result.Error);
        }
        catch (Exception ex) when (ex is DbUpdateException or IOException)
        {
            Logger.LogWarning(ex, "Không thể cập nhật ảnh đại diện {PersonId}", id);
            ModelState.AddModelError(string.Empty, "Không lưu được ảnh đại diện. Vui lòng thử lại.");
        }
        return await OnGetAsync(id, ct);
    }
}
