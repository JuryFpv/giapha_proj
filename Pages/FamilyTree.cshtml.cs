using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GiaPhaWeb.Pages;

public class FamilyTreeModel : PageModel
{
    private readonly IFamilyTreeService _familyTreeService;

    public FamilyTreeModel(IFamilyTreeService familyTreeService)
    {
        _familyTreeService = familyTreeService;
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    public FamilyTreeDto Tree { get; private set; } = new();
    public string TreeJson { get; private set; } = "{}";
    public bool CanViewSensitiveInfo { get; private set; }
    public string CurrentUserRoleLabel { get; private set; } = "Khách";

    /// <summary>
    /// Chỉ Admin và Member đã đăng nhập mới được xem thông tin nhạy cảm của người còn sống.
    /// </summary>
    private bool ResolveCanViewSensitiveInfo() =>
        User.Identity?.IsAuthenticated == true
        && (User.IsInRole("Admin") || User.IsInRole("Member"));

    public async Task OnGetAsync()
    {
        CanViewSensitiveInfo = ResolveCanViewSensitiveInfo();
        CurrentUserRoleLabel = !CanViewSensitiveInfo
            ? "Khách (thông tin công khai)"
            : User.IsInRole("Admin") ? "Quản trị (Admin)" : "Thành viên (Member)";

        Tree = await _familyTreeService.GetFamilyTreeAsync();

        // Escape thêm các ký tự nhạy cảm HTML để nhúng an toàn vào thẻ <script type="application/json">
        TreeJson = JsonSerializer.Serialize(Tree, JsonOptions)
            .Replace("<", "\\u003C")
            .Replace(">", "\\u003E")
            .Replace("&", "\\u0026");
    }

    public async Task<IActionResult> OnGetDetailsAsync(int id)
    {
        var detail = await _familyTreeService.GetPersonDetailAsync(id, ResolveCanViewSensitiveInfo());
        if (detail == null)
            return NotFound();

        return new JsonResult(detail, JsonOptions);
    }
}
