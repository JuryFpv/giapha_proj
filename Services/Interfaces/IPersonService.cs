using System.Security.Claims;
using GiaPhaWeb.DTOs;

namespace GiaPhaWeb.Services.Interfaces;

public interface IPersonService
{
    Task<PersonListDto> ListAsync(ClaimsPrincipal viewer, string? search, int? generation, bool? isAlive, int page, CancellationToken ct = default);
    Task<PersonProfileDto?> GetProfileAsync(int id, ClaimsPrincipal viewer, CancellationToken ct = default);
    Task<List<PersonOptionDto>> GetOptionsAsync(int? excludeId, ClaimsPrincipal viewer, CancellationToken ct = default);
    Task<PersonEditInput?> GetEditAsync(int id, ClaimsPrincipal viewer, CancellationToken ct = default);
    Task<PersonSaveResult> SaveAsync(int? id, PersonEditInput input, ClaimsPrincipal viewer, CancellationToken ct = default);
    Task<PersonSaveResult> DeleteAsync(int id, ClaimsPrincipal viewer, CancellationToken ct = default);
}
