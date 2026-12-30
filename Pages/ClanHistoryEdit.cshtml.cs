using System.ComponentModel.DataAnnotations;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Helpers;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GiaPhaWeb.Pages;

[Authorize(Roles = "Admin")]
public class ClanHistoryEditModel : PageModel
{
    private const int MaxRawEditorLength = 100_000;

    private readonly IClanHistoryService _clanHistoryService;

    public ClanHistoryEditModel(IClanHistoryService clanHistoryService)
    {
        _clanHistoryService = clanHistoryService;
    }

    [BindProperty]
    [Required(ErrorMessage = "Vui lòng nhập tên dòng họ.")]
    [StringLength(200, ErrorMessage = "Tên dòng họ tối đa 200 ký tự.")]
    [Display(Name = "Tên dòng họ")]
    public string? ClanName { get; set; }

    [BindProperty]
    [StringLength(200, ErrorMessage = "Tên thủy tổ tối đa 200 ký tự.")]
    [Display(Name = "Thủy tổ")]
    public string? AncestorName { get; set; }

    [BindProperty]
    [StringLength(300, ErrorMessage = "Địa chỉ tối đa 300 ký tự.")]
    [Display(Name = "Địa chỉ từ đường / quê quán")]
    public string? HomeAddress { get; set; }

    [BindProperty]
    public string? PhaKy { get; set; }

    [BindProperty]
    public string? TocUoc { get; set; }

    [BindProperty]
    public string? LichSu { get; set; }

    public DateTime? UpdatedAt { get; private set; }

    public async Task OnGetAsync()
    {
        var clan = await _clanHistoryService.GetAsync(HttpContext.RequestAborted);
        ClanName = clan.ClanName;
        AncestorName = clan.AncestorName;
        HomeAddress = clan.HomeAddress;
        PhaKy = HtmlSanitizer.Sanitize(clan.PhaKy);
        TocUoc = HtmlSanitizer.Sanitize(clan.TocUoc);
        LichSu = HtmlSanitizer.Sanitize(clan.LichSu);
        UpdatedAt = clan.UpdatedAt;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Chặn nội dung quá dài trước khi làm sạch để không bị cắt bớt âm thầm
        // (không dùng || để luôn kiểm tra đủ cả 3 trường)
        bool tooLong = ExceedsLimit(PhaKy, nameof(PhaKy), "Phả ký");
        tooLong |= ExceedsLimit(TocUoc, nameof(TocUoc), "Tộc ước");
        tooLong |= ExceedsLimit(LichSu, nameof(LichSu), "Lịch sử dòng họ");

        // Luôn làm sạch HTML trước khi lưu và trước khi hiển thị lại (kể cả khi có lỗi nhập liệu)
        PhaKy = HtmlSanitizer.Sanitize(PhaKy);
        TocUoc = HtmlSanitizer.Sanitize(TocUoc);
        LichSu = HtmlSanitizer.Sanitize(LichSu);

        if (tooLong || !ModelState.IsValid)
            return Page();

        await _clanHistoryService.UpdateAsync(new ClanInfoUpdateRequest
        {
            ClanName = ClanName,
            AncestorName = AncestorName,
            HomeAddress = HomeAddress,
            PhaKy = PhaKy,
            TocUoc = TocUoc,
            LichSu = LichSu
        }, HttpContext.RequestAborted);

        TempData["SavedMessage"] = "Đã lưu nội dung Phả ký & Tộc ước. Trang Phả ký đã được cập nhật.";
        return RedirectToPage("/ClanHistory");
    }

    private bool ExceedsLimit(string? value, string fieldName, string label)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= MaxRawEditorLength)
            return false;

        ModelState.AddModelError(fieldName, $"Nội dung {label} quá dài (tối đa {MaxRawEditorLength:N0} ký tự).");
        return true;
    }
}
