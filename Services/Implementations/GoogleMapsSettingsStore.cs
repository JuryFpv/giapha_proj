using System.Security.Claims;
using System.Text.Json;
using GiaPhaWeb.Options;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace GiaPhaWeb.Services.Implementations;

/// <summary>Private, protected configuration outside wwwroot; updates apply on the next request.</summary>
public sealed class GoogleMapsSettingsStore(IWebHostEnvironment environment,
    IDataProtectionProvider protection, IOptionsMonitor<GoogleMapsOptions> defaults)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly IDataProtector protector = protection.CreateProtector("GiaPhaWeb.GoogleMapsSettings.v1");
    private string FilePath => Path.Combine(environment.ContentRootPath, "App_Data", "google-maps.protected");

    public async Task<GoogleMapsOptions> GetAsync(CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try { return await ReadAsync(ct); }
        finally { gate.Release(); }
    }

    private async Task<GoogleMapsOptions> ReadAsync(CancellationToken ct)
    {
        if (!File.Exists(FilePath)) return new() { ApiKey = defaults.CurrentValue.ApiKey, MapId = defaults.CurrentValue.MapId };
        var content = await File.ReadAllTextAsync(FilePath, ct);
        return JsonSerializer.Deserialize<GoogleMapsOptions>(protector.Unprotect(content))
            ?? throw new InvalidDataException("Cấu hình Google Maps không hợp lệ.");
    }

    public async Task SaveAsync(string? newKey, string? mapId, bool disable, ClaimsPrincipal user, CancellationToken ct)
    {
        if (user.Identity?.IsAuthenticated != true || !user.IsInRole("Admin")) throw new UnauthorizedAccessException();
        await gate.WaitAsync(ct);
        try
        {
            var value = disable ? new GoogleMapsOptions() : await ReadAsync(ct);
            if (!disable)
            {
                if (!string.IsNullOrWhiteSpace(newKey)) value.ApiKey = newKey.Trim();
                value.MapId = mapId?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(value.ApiKey) || string.IsNullOrWhiteSpace(value.MapId))
                    throw new ArgumentException("Cần nhập API key và Map ID để bật bản đồ.");
                if (value.ApiKey.Length > 256 || value.MapId.Length > 256
                    || !value.ApiKey.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
                    || !value.MapId.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
                    throw new ArgumentException("Chỉ nhập giá trị key/ID, không nhập URL; chỉ chấp nhận chữ, số, dấu gạch ngang và gạch dưới (tối đa 256 ký tự).");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temporary = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await File.WriteAllTextAsync(temporary, protector.Protect(JsonSerializer.Serialize(value)), ct);
                File.Move(temporary, FilePath, overwrite: true);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        finally { gate.Release(); }
    }
}
