using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using GiaPhaWeb.Data;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Models;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GiaPhaWeb.Services.Implementations;

public class DashboardService(ApplicationDbContext db, IDeathAnniversaryService anniversaries) : IDashboardService
{
    public static bool CanSeeLocations(ClaimsPrincipal viewer) => viewer.Identity?.IsAuthenticated == true
        && (viewer.IsInRole("Admin") || viewer.IsInRole("Member"));
    private static void RequireAdmin(ClaimsPrincipal viewer)
    {
        if (viewer.Identity?.IsAuthenticated != true || !viewer.IsInRole("Admin")) throw new UnauthorizedAccessException();
    }

    public async Task<DashboardDto> GetAsync(ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        var internalAccess = CanSeeLocations(viewer);
        var result = new DashboardDto
        {
            Blocks = await db.DashboardBlocks.AsNoTracking().Where(b => b.Enabled).OrderBy(b => b.SortOrder).ThenBy(b => b.Id).ToListAsync(ct),
            Population = await db.Persons.CountAsync(ct),
            Alive = await db.Persons.CountAsync(p => p.IsAlive, ct),
            Generations = await db.Persons.Select(p => p.Generation).Distinct().CountAsync(ct),
            Located = await db.Persons.CountAsync(p => p.SettlementConfirmed && p.SettlementLatitude != null && p.SettlementLongitude != null, ct),
            MediaCount = await db.MediaFiles.CountAsync(m => internalAccess || m.IsPublic, ct)
        };
        // Public aggregate projections deliberately exclude all person identifiers and coordinates.
        var areas = await db.Persons.AsNoTracking().Select(p => new { p.SettlementProvince, p.SettlementRegion, p.SettlementDistrict, p.SettlementWard }).ToListAsync(ct);
        result.Districts = areas.GroupBy(p => new {
                Province = string.IsNullOrWhiteSpace(p.SettlementProvince) ? "Chưa rõ tỉnh/thành" : p.SettlementProvince.Trim(),
                District = !string.IsNullOrWhiteSpace(p.SettlementDistrict) ? p.SettlementDistrict.Trim()
                    : !string.IsNullOrWhiteSpace(p.SettlementWard) ? p.SettlementWard.Trim() : "Chưa rõ huyện/xã"
            })
            .Select(g => new DashboardCount($"{g.Key.District}, {g.Key.Province}", g.Count()))
            .OrderByDescending(x => x.Count).ThenBy(x => x.Label).ToList();
        result.Regions = areas.GroupBy(p => string.IsNullOrWhiteSpace(p.SettlementRegion) ? "Chưa xác định" : p.SettlementRegion)
            .Select(g => new DashboardCount(g.Key!, g.Count())).OrderByDescending(x => x.Count).ToList();
        result.Provinces = areas.GroupBy(p => string.IsNullOrWhiteSpace(p.SettlementProvince) ? "Chưa xác định" : p.SettlementProvince.Trim())
            .Select(g => new DashboardCount(g.Key!, g.Count())).OrderByDescending(x => x.Count).ThenBy(x => x.Label).ToList();
        result.GenerationCounts = (await db.Persons.AsNoTracking().GroupBy(p => p.Generation)
            .Select(g => new { Generation = g.Key, Count = g.Count() }).OrderBy(g => g.Generation).ToListAsync(ct))
            .Select(g => new DashboardCount($"Đời {g.Generation}", g.Count)).ToList();
        result.MediaTypes = (await db.MediaFiles.AsNoTracking().Where(m => internalAccess || m.IsPublic)
            .GroupBy(m => m.MediaType).Select(g => new { Type = g.Key, Count = g.Count() }).OrderBy(g => g.Type).ToListAsync(ct))
            .Select(g => new DashboardCount(g.Type switch { "Image" => "Hình ảnh", "Audio" => "Âm thanh", "Video" => "Video", "Document" => "Tài liệu", _ => "Khác" }, g.Count)).ToList();
        if (result.Blocks.Any(b => b.Kind == "Anniversaries"))
            result.Anniversaries = (await anniversaries.GetUpcomingAsync(DateTime.Today, 60, ct)).Take(5).ToList();
        if (result.Blocks.Any(b => b.Kind == "Media"))
            result.Media = await db.MediaFiles.AsNoTracking().Where(m => internalAccess || m.IsPublic)
                .OrderByDescending(m => m.UploadedAt).ThenByDescending(m => m.Id).Take(4)
                .Select(m => new MediaItemDto { Id = m.Id, Title = m.Title, MediaType = m.MediaType, UploadedAt = m.UploadedAt }).ToListAsync(ct);
        return result;
    }

    public Task<List<SettlementMarker>> GetMarkersAsync(ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        if (!CanSeeLocations(viewer)) throw new UnauthorizedAccessException();
        return db.Persons.AsNoTracking().Where(p => p.SettlementConfirmed && p.SettlementLatitude != null && p.SettlementLongitude != null)
            .OrderBy(p => p.Id).Select(p => new SettlementMarker(p.Id, p.FullName,
                (p.SettlementWard ?? p.SettlementDistrict ?? "") + ", " + p.SettlementProvince,
                p.SettlementLatitude!.Value, p.SettlementLongitude!.Value)).ToListAsync(ct);
    }

    public Task<List<DashboardBlock>> GetBlocksAsync(ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        RequireAdmin(viewer);
        return db.DashboardBlocks.AsNoTracking().OrderBy(b => b.SortOrder).ThenBy(b => b.Id).ToListAsync(ct);
    }

    public async Task<bool> SaveBlockAsync(DashboardBlockInput input, ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        RequireAdmin(viewer);
        Validator.ValidateObject(input, new ValidationContext(input), true);
        var block = input.Id.HasValue ? await db.DashboardBlocks.FindAsync([input.Id.Value], ct) : new DashboardBlock();
        if (block == null) return false;
        if (!input.Id.HasValue) db.DashboardBlocks.Add(block);
        block.Title = input.Title.Trim(); block.Kind = input.Kind; block.SortOrder = input.SortOrder;
        block.Enabled = input.Enabled; block.ChartType = input.ChartType;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteBlockAsync(int id, ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        RequireAdmin(viewer);
        var block = await db.DashboardBlocks.FindAsync([id], ct);
        if (block == null) return false;
        db.DashboardBlocks.Remove(block);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
