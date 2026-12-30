using System.Security.Claims;
using GiaPhaWeb.Data;
using GiaPhaWeb.DTOs;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

namespace GiaPhaWeb.Services.Implementations;

public class PersonAvatarService(ApplicationDbContext db, IStorageService storage) : IPersonAvatarService
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public async Task<PersonSaveResult> UpdateAsync(int personId, IFormFile? image, bool remove, ClaimsPrincipal viewer, CancellationToken ct = default)
    {
        if (viewer.Identity?.IsAuthenticated != true || !viewer.IsInRole("Admin")) throw new UnauthorizedAccessException();
        var person = await db.Persons.SingleOrDefaultAsync(p => p.Id == personId, ct);
        if (person == null) return new(null, NotFound: true);
        if (remove && image != null) return new(null, "Chỉ chọn tải ảnh mới hoặc gỡ ảnh, không chọn cả hai.");
        if (remove)
        {
            person.AvatarUrl = null;
            await db.SaveChangesAsync(ct);
            return new(personId);
        }
        if (image == null || image.Length == 0) return new(null, "Vui lòng chọn ảnh JPG, PNG hoặc WebP.");
        if (image.Length > MaxBytes) return new(null, "Ảnh đại diện không được vượt quá 5 MB.");
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp")) return new(null, "Chỉ hỗ trợ JPG, PNG hoặc WebP; không hỗ trợ SVG/GIF.");
        await using var source = image.OpenReadStream();
        using var input = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await source.ReadAsync(buffer, ct)) != 0)
        {
            if (input.Length + read > MaxBytes) return new(null, "Ảnh đại diện không được vượt quá 5 MB.");
            await input.WriteAsync(buffer.AsMemory(0, read), ct);
        }
        using var output = new MemoryStream();
        try
        {
            input.Position = 0;
            var info = await Image.IdentifyAsync(input, ct);
            if (info == null || (long)info.Width * info.Height > 16_000_000 || info.Width > 8000 || info.Height > 8000)
                return new(null, "Ảnh không hợp lệ hoặc quá lớn (tối đa 16 triệu điểm ảnh, mỗi cạnh 8000 px).");
            input.Position = 0;
            using var decoded = await Image.LoadAsync(new SixLabors.ImageSharp.Formats.DecoderOptions { MaxFrames = 1 }, input, ct);
            var format = decoded.Metadata.DecodedImageFormat?.Name;
            if (format is not ("JPEG" or "PNG" or "WEBP")) return new(null, "Nội dung tệp không phải ảnh JPG, PNG hoặc WebP được hỗ trợ.");
            decoded.Mutate(x => x.AutoOrient().Resize(new ResizeOptions { Size = new Size(640, 640), Mode = ResizeMode.Max }));
            decoded.Metadata.ExifProfile = null; decoded.Metadata.XmpProfile = null;
            decoded.Metadata.IptcProfile = null; decoded.Metadata.IccProfile = null;
            await decoded.SaveAsJpegAsync(output, new JpegEncoder { Quality = 85 }, ct);
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException or NotSupportedException)
        {
            return new(null, "Không đọc được ảnh. Hãy chọn tệp JPG, PNG hoặc WebP hợp lệ.");
        }
        output.Position = 0;
        var saved = await storage.SaveAsync(output, ".jpg", DateTime.UtcNow, ct);
        person.AvatarUrl = saved.PublicUrl;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { await storage.DeleteAsync(saved.PublicUrl, CancellationToken.None); throw; }
        // Existing files can be referenced elsewhere: replacing/removing an avatar never deletes them.
        return new(personId);
    }
}
