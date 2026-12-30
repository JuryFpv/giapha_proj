using System.Security.Claims;
using GiaPhaWeb.DTOs;

namespace GiaPhaWeb.Services.Interfaces;

public interface IPersonAvatarService
{
    Task<PersonSaveResult> UpdateAsync(int personId, IFormFile? image, bool remove, ClaimsPrincipal viewer, CancellationToken ct = default);
}
