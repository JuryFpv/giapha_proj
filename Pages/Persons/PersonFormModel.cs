using GiaPhaWeb.DTOs;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GiaPhaWeb.Pages.Persons;

public abstract class PersonFormModel(IPersonService service, ILogger logger) : PageModel
{
    protected IPersonService Service => service;
    protected ILogger Logger => logger;
    [BindProperty] public PersonEditInput Input { get; set; } = new();
    public List<SelectListItem> FatherOptions { get; private set; } = [];
    public List<SelectListItem> MotherOptions { get; private set; } = [];
    public List<SelectListItem> SpouseOptions { get; private set; } = [];

    protected async Task LoadOptionsAsync(int? id, CancellationToken ct)
    {
        var options = await service.GetOptionsAsync(id, User, ct);
        FatherOptions = options.Where(x => x.Gender == "Nam").Select(x => new SelectListItem(x.Label, x.Id.ToString())).ToList();
        MotherOptions = options.Where(x => x.Gender == "Nữ").Select(x => new SelectListItem(x.Label, x.Id.ToString())).ToList();
        // Both genders are listed so changing Gender never requires a JS-dependent form refresh.
        SpouseOptions = options.Select(x => new SelectListItem(x.Label + $" — {x.Gender}", x.Id.ToString())).ToList();
    }

    protected async Task<IActionResult> SaveAsync(int? id, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var result = await service.SaveAsync(id, Input, User, ct);
                if (result.NotFound) return NotFound();
                if (result.Error == null && result.Id.HasValue)
                {
                    TempData["StatusMessage"] = id.HasValue ? "Đã cập nhật thành viên và quan hệ gia đình." : "Đã thêm thành viên và quan hệ gia đình.";
                    return RedirectToPage("Details", new { id = result.Id.Value });
                }
                ModelState.AddModelError(string.Empty, result.Error ?? "Không thể lưu thành viên.");
            }
            catch (DbUpdateException ex)
            {
                logger.LogWarning(ex, "Không thể lưu hồ sơ thành viên {PersonId}", id);
                ModelState.AddModelError(string.Empty, "Dữ liệu đã thay đổi hoặc quan hệ không hợp lệ. Vui lòng tải lại trang và thử lại.");
            }
        }
        if (id.HasValue)
        {
            var existing = await service.GetEditAsync(id.Value, User, ct);
            if (existing == null) return NotFound();
            Input.HasAdditionalRelations = existing.HasAdditionalRelations;
        }
        await LoadOptionsAsync(id, ct);
        return Page();
    }
}
