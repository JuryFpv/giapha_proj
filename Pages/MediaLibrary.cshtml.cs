using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Options;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

namespace GiaPhaWeb.Pages;

[RequestSizeLimit(MediaStorageOptions.MaxRequestSizeBytes)]
[RequestFormLimits(MultipartBodyLengthLimit = MediaStorageOptions.MaxRequestSizeBytes)]
public class MediaLibraryModel : PageModel
{
    private static readonly string[] AllowedTypeFilters = { "image", "audio", "video", "document" };

    private readonly IMediaService _mediaService;
    private readonly MediaStorageOptions _storageOptions;

    public MediaLibraryModel(IMediaService mediaService, IOptions<MediaStorageOptions> storageOptions)
    {
        _mediaService = mediaService;
        _storageOptions = storageOptions.Value;
    }

    [BindProperty]
    public MediaUploadForm Upload { get; set; } = new();

    public List<MediaItemDto> Items { get; private set; } = new();

    /// <summary>Danh sách thành viên cho ô chọn "Gắn với thành viên" (chỉ tải khi là Admin).</summary>
    public List<MediaPersonOptionDto> PersonOptions { get; private set; } = new();

    public string ActiveType { get; private set; } = "all";
    public string? SearchQuery { get; private set; }
    public bool CanUpload { get; private set; }
    public bool CanViewNonPublic { get; private set; }
    public bool UploadPanelOpen { get; private set; }

    public int CountAll { get; private set; }
    public int CountImage { get; private set; }
    public int CountAudio { get; private set; }
    public int CountVideo { get; private set; }
    public int CountDocument { get; private set; }

    public long MaxImageSizeMb => Math.Max(1, _storageOptions.MaxImageSizeMb);
    public long MaxAudioSizeMb => Math.Max(1, _storageOptions.MaxAudioSizeMb);
    public long MaxVideoSizeMb => Math.Max(1, _storageOptions.MaxVideoSizeMb);
    public long MaxDocumentSizeMb => Math.Max(1, _storageOptions.MaxDocumentSizeMb);
    public string AcceptedExtensions => ".jpg,.jpeg,.png,.webp,.mp3,.wav,.mp4,.pdf";

    [TempData]
    public string? SuccessMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    private bool IsAdmin => User.Identity?.IsAuthenticated == true && User.IsInRole("Admin");
    private bool IsMember => User.Identity?.IsAuthenticated == true && User.IsInRole("Member");

    public async Task OnGetAsync(string? type, string? q)
    {
        await LoadAsync(type, q);
    }

    public async Task<IActionResult> OnPostUploadAsync()
    {
        if (!IsAdmin)
            return Forbid();

        // Giữ lại form đang mở để người dùng thấy thông báo lỗi và sửa lại
        UploadPanelOpen = true;

        if (!ModelState.IsValid)
        {
            await LoadAsync(null, null);
            return Page();
        }

        var request = new MediaUploadRequest
        {
            File = Upload.File,
            Title = Upload.Title,
            Description = Upload.Description,
            EventName = Upload.EventName,
            PersonId = Upload.PersonId,
            YearTaken = Upload.YearTaken,
            IsPublic = Upload.IsPublic
        };

        string? uploadedBy = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
        var result = await _mediaService.UploadAsync(request, uploadedBy, HttpContext.RequestAborted);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Không thể tải tư liệu lên kho.");
            await LoadAsync(null, null);
            return Page();
        }

        SuccessMessage = $"Đã tải tư liệu “{result.Item?.Title}” lên kho.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, string? type, string? q)
    {
        if (!IsAdmin)
            return Forbid();

        bool deleted = await _mediaService.DeleteAsync(id, HttpContext.RequestAborted);
        if (deleted)
            SuccessMessage = "Đã xóa tư liệu khỏi kho.";
        else
            ErrorMessage = "Không tìm thấy tư liệu cần xóa (có thể đã được xóa trước đó).";

        string? normalizedType = NormalizeTypeFilter(type);
        string? normalizedQuery = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        return RedirectToPage(new { type = normalizedType, q = normalizedQuery });
    }

    private async Task LoadAsync(string? type, string? q)
    {
        CanUpload = IsAdmin;
        CanViewNonPublic = IsAdmin || IsMember;
        ActiveType = NormalizeTypeFilter(type) ?? "all";
        SearchQuery = string.IsNullOrWhiteSpace(q) ? null : q.Trim();

        var allItems = await _mediaService.GetLibraryAsync(CanViewNonPublic, HttpContext.RequestAborted);

        CountAll = allItems.Count;
        CountImage = allItems.Count(i => i.IsImage);
        CountAudio = allItems.Count(i => i.IsAudio);
        CountVideo = allItems.Count(i => i.IsVideo);
        CountDocument = allItems.Count(i => i.IsDocument);

        IEnumerable<MediaItemDto> filtered = allItems;

        filtered = ActiveType switch
        {
            "image" => filtered.Where(i => i.IsImage),
            "audio" => filtered.Where(i => i.IsAudio),
            "video" => filtered.Where(i => i.IsVideo),
            "document" => filtered.Where(i => i.IsDocument),
            _ => filtered
        };

        if (SearchQuery != null)
        {
            string term = SearchQuery;
            filtered = filtered.Where(i => MatchesSearch(i, term));
        }

        Items = filtered.ToList();

        if (CanUpload)
            PersonOptions = await _mediaService.GetPersonOptionsAsync(HttpContext.RequestAborted);
    }

    private static bool MatchesSearch(MediaItemDto item, string term)
    {
        static bool Contains(string? source, string value)
            => !string.IsNullOrEmpty(source) && source.IndexOf(value, StringComparison.CurrentCultureIgnoreCase) >= 0;

        return Contains(item.Title, term)
               || Contains(item.Description, term)
               || Contains(item.PersonName, term)
               || Contains(item.EventName, term)
               || Contains(item.OriginalFileName, term)
               || (item.YearTaken.HasValue && item.YearTaken.Value.ToString().Contains(term, StringComparison.Ordinal));
    }

    private static string? NormalizeTypeFilter(string? type)
    {
        if (string.IsNullOrWhiteSpace(type))
            return null;
        string normalized = type.Trim().ToLowerInvariant();
        return AllowedTypeFilters.Contains(normalized) ? normalized : null;
    }

    public class MediaUploadForm
    {
        [StringLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự.")]
        [Display(Name = "Tiêu đề")]
        public string? Title { get; set; }

        [StringLength(1000, ErrorMessage = "Mô tả tối đa 1.000 ký tự.")]
        [Display(Name = "Mô tả ngắn")]
        public string? Description { get; set; }

        [StringLength(200, ErrorMessage = "Tên sự kiện tối đa 200 ký tự.")]
        [Display(Name = "Sự kiện / dịp")]
        public string? EventName { get; set; }

        [Display(Name = "Gắn với thành viên")]
        public int? PersonId { get; set; }

        [Range(1000, 2100, ErrorMessage = "Năm ghi/chụp phải nằm trong khoảng 1000 – 2100.")]
        [Display(Name = "Năm ghi / chụp")]
        public int? YearTaken { get; set; }

        [Display(Name = "Công khai")]
        public bool IsPublic { get; set; } = true;

        [Display(Name = "Tệp tư liệu")]
        public IFormFile? File { get; set; }
    }
}
