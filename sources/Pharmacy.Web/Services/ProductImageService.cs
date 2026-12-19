namespace Pharmacy.Web.Services;

using SkiaSharp;

/// <summary>Проверяет загруженные фотографии и сохраняет их в едином формате.</summary>
public static class ProductImageService
{
    public const long MaxUploadBytes = 5 * 1024 * 1024;
    private const long MaxPixels = 12_000_000;
    private const int MaxDimension = 6000;
    private const int OutputDimension = 1400;

    /// <summary>Декодирует JPEG, PNG или WebP и удаляет исходные метаданные.</summary>
    public static async Task<byte[]> PrepareAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > MaxUploadBytes)
        {
            throw new InvalidDataException("Выберите изображение размером до 5 МБ.");
        }

        using var input = new MemoryStream((int)file.Length);
        await file.CopyToAsync(input, cancellationToken);
        if (input.Length > MaxUploadBytes || !HasSupportedSignature(input.GetBuffer().AsSpan(0, (int)input.Length)))
        {
            throw new InvalidDataException("Поддерживаются только файлы JPEG, PNG и WebP.");
        }

        input.Position = 0;
        using var codec = SKCodec.Create(input);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
        {
            throw new InvalidDataException("Не удалось прочитать изображение.");
        }

        var width = codec.Info.Width;
        var height = codec.Info.Height;
        if (width <= 0 || height <= 0 || width > MaxDimension || height > MaxDimension
            || (long)width * height > MaxPixels || codec.FrameCount > 1)
        {
            throw new InvalidDataException("Изображение слишком большое или содержит анимацию.");
        }

        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(info);
        if (codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
        {
            throw new InvalidDataException("Файл изображения повреждён.");
        }

        var origin = codec.EncodedOrigin;
        var swapped = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var orientedWidth = swapped ? height : width;
        var orientedHeight = swapped ? width : height;
        var scale = Math.Min(1f, (float)OutputDimension / Math.Max(orientedWidth, orientedHeight));
        var outputInfo = new SKImageInfo(Math.Max(1, (int)Math.Round(orientedWidth * scale)),
            Math.Max(1, (int)Math.Round(orientedHeight * scale)), SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(outputInfo) ?? throw new InvalidDataException("Не удалось обработать изображение.");
        using var image = SKImage.FromBitmap(bitmap);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        canvas.SetMatrix(OrientationMatrix(origin, width, height, scale));
        canvas.DrawImage(image, new SKRect(0, 0, width, height),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), null);
        using var result = surface.Snapshot();
        using var encoded = result.Encode(SKEncodedImageFormat.Webp, 85)
            ?? throw new InvalidDataException("Не удалось сохранить изображение.");
        return encoded.ToArray();
    }

    private static bool HasSupportedSignature(ReadOnlySpan<byte> bytes)
    {
        return (bytes.Length >= 3 && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff)
            || (bytes.Length >= 8 && bytes[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            || (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes.Slice(8, 4).SequenceEqual("WEBP"u8));
    }

    private static SKMatrix OrientationMatrix(SKEncodedOrigin origin, int width, int height, float scale)
    {
        var (a, b, c, d, e, f) = origin switch
        {
            SKEncodedOrigin.TopRight => (-1f, 0f, (float)width, 0f, 1f, 0f),
            SKEncodedOrigin.BottomRight => (-1f, 0f, (float)width, 0f, -1f, (float)height),
            SKEncodedOrigin.BottomLeft => (1f, 0f, 0f, 0f, -1f, (float)height),
            SKEncodedOrigin.LeftTop => (0f, 1f, 0f, 1f, 0f, 0f),
            SKEncodedOrigin.RightTop => (0f, -1f, (float)height, 1f, 0f, 0f),
            SKEncodedOrigin.RightBottom => (0f, -1f, (float)height, -1f, 0f, (float)width),
            SKEncodedOrigin.LeftBottom => (0f, 1f, 0f, -1f, 0f, (float)width),
            _ => (1f, 0f, 0f, 0f, 1f, 0f)
        };
        return new SKMatrix
        {
            ScaleX = a * scale, SkewX = b * scale, TransX = c * scale,
            SkewY = d * scale, ScaleY = e * scale, TransY = f * scale, Persp2 = 1
        };
    }
}
