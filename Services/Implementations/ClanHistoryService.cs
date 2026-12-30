using GiaPhaWeb.Data;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Helpers;
using GiaPhaWeb.Models;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GiaPhaWeb.Services.Implementations;

/// <summary>
/// Đọc/ghi nội dung Phả ký, Tộc ước, Lịch sử dòng họ (bảng ClanInfo).
/// Mọi nội dung HTML đều được làm sạch bằng <see cref="HtmlSanitizer"/> trước khi lưu và trước khi trả về.
/// </summary>
public class ClanHistoryService : IClanHistoryService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ClanHistoryService> _logger;

    public ClanHistoryService(ApplicationDbContext context, ILogger<ClanHistoryService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ClanInfoDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var entity = await _context.ClanInfos.AsNoTracking()
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (entity == null)
            return new ClanInfoDto();

        return MapToDto(entity);
    }

    public async Task<ClanInfoDto> UpdateAsync(ClanInfoUpdateRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ClanInfos
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync(cancellationToken);

        bool isNew = entity == null;
        entity ??= new ClanInfo();

        string clanName = string.IsNullOrWhiteSpace(request.ClanName) ? "Dòng họ Nguyễn" : request.ClanName.Trim();
        if (clanName.Length > 200)
            clanName = clanName[..200];

        entity.ClanName = clanName;
        entity.AncestorName = Truncate(NullIfEmpty(request.AncestorName), 200);
        entity.HomeAddress = Truncate(NullIfEmpty(request.HomeAddress), 300);
        entity.PhaKy = NullIfEmpty(HtmlSanitizer.Sanitize(request.PhaKy));
        entity.TocUoc = NullIfEmpty(HtmlSanitizer.Sanitize(request.TocUoc));
        entity.LichSu = NullIfEmpty(HtmlSanitizer.Sanitize(request.LichSu));
        entity.UpdatedAt = DateTime.Now;

        if (isNew)
            _context.ClanInfos.Add(entity);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Đã cập nhật nội dung Phả ký & Tộc ước của '{ClanName}' lúc {UpdatedAt:dd/MM/yyyy HH:mm}.",
            entity.ClanName, entity.UpdatedAt);

        return MapToDto(entity);
    }

    private static ClanInfoDto MapToDto(ClanInfo entity) => new()
    {
        Id = entity.Id,
        ClanName = entity.ClanName,
        AncestorName = entity.AncestorName,
        HomeAddress = entity.HomeAddress,
        PhaKy = NullIfEmpty(HtmlSanitizer.Sanitize(entity.PhaKy)),
        TocUoc = NullIfEmpty(HtmlSanitizer.Sanitize(entity.TocUoc)),
        LichSu = NullIfEmpty(HtmlSanitizer.Sanitize(entity.LichSu)),
        UpdatedAt = entity.UpdatedAt
    };

    private static string? NullIfEmpty(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Truncate(string? value, int maxLength)
        => value == null || value.Length <= maxLength ? value : value[..maxLength];
}
