using System;
using System.IO;
using System.IO.Compression;
using SkiaSharp;
using SkiaSharp.Skottie;

namespace Loomgram;

internal sealed class MenuIconFrames : IDisposable
{
    private readonly Animation animation;
    private readonly SKBitmap bitmap;
    internal const int Pixels = 36;
    internal double Fps => animation.Fps;
    internal double Duration => animation.Duration.TotalSeconds;

    private static bool Known(string key) =>
        key is "menu_camera" or "menu_file" or "menu_music" or "menu_shared_media";

    internal static bool TryParse(string name, out string key, out bool hot)
    {
        key = "";
        hot = name.EndsWith(":menu:hot", StringComparison.Ordinal);
        if (!name.StartsWith("lottie:menu_", StringComparison.Ordinal) ||
            (!hot && !name.EndsWith(":menu", StringComparison.Ordinal))) return false;
        key = name[7..^(hot ? 9 : 5)];
        return Known(key);
    }

    internal MenuIconFrames(string key)
    {
        if (!Known(key)) throw new ArgumentException(nameof(key));
        using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "ui", "screens", "telegram", "menu", key + ".tgs"));
        using var gzip = new GZipStream(file, CompressionMode.Decompress);
        using var data = new MemoryStream();
        gzip.CopyTo(data);
        data.Position = 0;
        animation = Animation.Create(data) ?? throw new InvalidDataException();
        if (!(Fps > 0 && Duration > 0))
        {
            animation.Dispose();
            throw new InvalidDataException();
        }
        bitmap = new SKBitmap(Pixels, Pixels, SKColorType.Bgra8888, SKAlphaType.Premul);
    }

    internal ReadOnlySpan<byte> Render(double seconds, uint tint)
    {
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        animation.SeekFrameTime(Math.Clamp(seconds, 0, Math.Max(0, Duration - 1 / Fps)));
        animation.Render(canvas, SKRect.Create(Pixels, Pixels));
        canvas.DrawColor(new SKColor(tint), SKBlendMode.SrcIn);
        canvas.Flush();
        return bitmap.GetPixelSpan();
    }

    public void Dispose()
    {
        animation.Dispose();
        bitmap.Dispose();
    }
}
