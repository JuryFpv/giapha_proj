using System.Security.Claims;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Models;

namespace GiaPhaWeb.Services.Interfaces;

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(ClaimsPrincipal viewer, CancellationToken ct = default);
    Task<List<SettlementMarker>> GetMarkersAsync(ClaimsPrincipal viewer, CancellationToken ct = default);
    Task<List<DashboardBlock>> GetBlocksAsync(ClaimsPrincipal viewer, CancellationToken ct = default);
    Task<bool> SaveBlockAsync(DashboardBlockInput input, ClaimsPrincipal viewer, CancellationToken ct = default);
    Task<bool> DeleteBlockAsync(int id, ClaimsPrincipal viewer, CancellationToken ct = default);
}
