using GiaPhaWeb.Options;
using GiaPhaWeb.Services.Interfaces;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace GiaPhaWeb.Services.Implementations;

/// <summary>
/// Tối ưu ảnh bằng SixLabors.ImageSharp:
/// - Tự xoay theo EXIF (AutoOrient) và loại bỏ metadata khi mã hóa lại.
/// - Resize cạnh dài về tối đa <see cref="MediaStorageOptions.ImageMaxDimension"/> (không phóng to ảnh nhỏ).
/// - Nén JPEG/WebP theo chất lượng cấu hình.
/// - Tạo thêm ảnh thu nhỏ cho lưới thư viện.
/// </summary>
public class ImageSharpImageProcessor : IImageProcessor
{
    private const long MaxPixels = 60_000_000; // chặn ảnh giải nén quá lớn (decompression bomb)

    private readonly MediaStorageOptions _options;
    private readonly ILogger<ImageSharpImageProcessor> _logger;

    public ImageSharpImageProcessor(IOptions<MediaStorageOptions> options, ILogger<ImageSharpImageProcessor> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ProcessedImage?> ProcessAsync(Stream input, string originalExtension, CancellationToken cancellationToken = default)
    {
        string ext = (originalExtension ?? string.Empty).Trim().ToLowerInvariant();
        if (ext == ".jpeg")
            ext = ".jpg";

        if (ext is not (".jpg" or ".png" or ".webp"))
            return null;

        try
        {
            using var image = await Image.LoadAsync(input, cancellationToken);

            if ((long)image.Width * image.Height > MaxPixels)
            {
                _logger.LogWarning("Ảnh quá lớn ({Width}x{Height}) - từ chối xử lý.", image.Width, image.Height);
                return null;
            }

            // Xoay ảnh theo thông tin EXIF (ảnh chụp điện thoại) trước khi xử lý
            image.Mutate(x => x.AutoOrient());

            int maxDimension = Math.Clamp(_options.ImageMaxDimension, 320, 4096);
            ResizeIfLarger(image, maxDimension);

            int quality = Math.Clamp(_options.ImageQuality, 30, 95);
            IImageEncoder encoder = ext switch
            {
                ".png" => new PngEncoder(),
                ".webp" => new WebpEncoder { Quality = quality },
                _ => new JpegEncoder { Quality = quality }
            };

            string contentType = ext switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };

            byte[] imageBytes = await EncodeAsync(image, encoder, cancellationToken);

            // Ảnh thu nhỏ: cạnh dài tối đa ThumbnailMaxDimension, không phóng to
            int thumbnailDimension = Math.Clamp(_options.ThumbnailMaxDimension, 120, 1200);
            using var thumbnail = image.Clone(x => { });
            ResizeIfLarger(thumbnail, thumbnailDimension);
            byte[] thumbnailBytes = await EncodeAsync(thumbnail, encoder, cancellationToken);

            return new ProcessedImage(
                imageBytes,
                ext,
                contentType,
                thumbnailBytes,
                contentType,
                image.Width,
                image.Height);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // UnknownImageFormatException, InvalidImageContentException, ảnh hỏng, không đủ bộ nhớ...
            _logger.LogWarning(ex, "Không thể đọc/xử lý ảnh tải lên ({Extension}).", originalExtension);
            return null;
        }
    }

    private static void ResizeIfLarger(Image image, int maxDimension)
    {
        int longestSide = Math.Max(image.Width, image.Height);
        if (longestSide <= maxDimension)
            return;

        double scale = (double)maxDimension / longestSide;
        int newWidth = Math.Max(1, (int)Math.Round(image.Width * scale));
        int newHeight = Math.Max(1, (int)Math.Round(image.Height * scale));

        image.Mutate(x => x.Resize(new ResizeOptions
        {
            Size = new Size(newWidth, newHeight),
            Mode = ResizeMode.Stretch,
            Sampler = KnownResamplers.Lanczos3
        }));
    }

    private static async Task<byte[]> EncodeAsync(Image image, IImageEncoder encoder, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await image.SaveAsync(buffer, encoder, cancellationToken);
        return buffer.ToArray();
    }
}
