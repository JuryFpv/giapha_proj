using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using GiaPhaWeb.Services.Implementations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GiaPhaWeb.Pages.Admin;

[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class GoogleMapsModel(GoogleMapsSettingsStore store, ILogger<GoogleMapsModel> logger) : PageModel
{
    [BindProperty, StringLength(256)] public string? ApiKey { get; set; }
    [BindProperty, StringLength(256)] public string? MapId { get; set; }
    [BindProperty] public bool Disable { get; set; }
    public bool HasKey { get; private set; }
    public bool IsConfigured { get; private set; }
    [TempData] public string? StatusMessage { get; set; }

    private async Task LoadStatusAsync(bool loadMapId, CancellationToken ct)
    {
        var current = await store.GetAsync(ct);
        HasKey = !string.IsNullOrWhiteSpace(current.ApiKey);
        IsConfigured = current.IsConfigured;
        if (loadMapId) MapId = current.MapId;
    }
    public async Task OnGetAsync(CancellationToken ct) => await LoadStatusAsync(true, ct);

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        try
        {
            if (ModelState.IsValid)
            {
                await store.SaveAsync(ApiKey, MapId, Disable, User, ct);
                StatusMessage = Disable ? "Đã tắt Google Maps và xóa cấu hình lưu qua trang quản trị." : "Đã lưu Google Maps. Trang chủ áp dụng ngay khi tải lại.";
                return RedirectToPage();
            }
        }
        catch (ArgumentException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException or System.Text.Json.JsonException)
        {
            logger.LogWarning("Không thể đọc/ghi cấu hình Google Maps ({ErrorType}).", ex.GetType().Name);
            ModelState.AddModelError(string.Empty, "Không lưu được cấu hình. Kiểm tra quyền ghi App_Data và khóa ASP.NET Data Protection trên máy chủ.");
        }
        ApiKey = null;
        ModelState.Remove(nameof(ApiKey));
        try { await LoadStatusAsync(false, ct); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException or System.Text.Json.JsonException) { }
        return Page();
    }
}
