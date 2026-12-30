using Loomgram;
using Loomgram.Telegram;
using SkiaSharp;

static void Check(bool success)
{
    if (!success) throw new InvalidOperationException("Unexpected sticker decode result.");
}

static byte[] Encode(int width, bool alpha, SKEncodedImageFormat format = SKEncodedImageFormat.Webp)
{
    using var bitmap = new SKBitmap(width, 2);
    bitmap.Erase(SKColors.Blue);
    if (alpha)
    {
        bitmap.SetPixel(0, 0, SKColors.Transparent);
        bitmap.SetPixel(1, 0, new SKColor(0, 0, 255, 128));
    }
    using var image = SKImage.FromBitmap(bitmap);
    using var data = image.Encode(format, 100);
    return data.ToArray();
}

var sticker = new StaticSticker(1, 4, 2);
var webp = Encode(4, true);
using (var bitmap = StickerDecoder.Decode(sticker, webp))
{
    Check(bitmap is { Width: 4, Height: 2, AlphaType: SKAlphaType.Premul });
    Check(bitmap.GetPixel(0, 0).Alpha == 0 && bitmap.GetPixel(1, 0).Alpha == 128);
}
using (var opaque = StickerDecoder.Decode(sticker, Encode(4, false)))
    Check(opaque?.GetPixel(0, 0).Alpha == 255);

Check(StickerDecoder.Decode(sticker, Encode(4, false, SKEncodedImageFormat.Png)) == null);
Check(StickerDecoder.Decode(sticker, webp.AsSpan(0, webp.Length - 1)) == null);
var oversized = new byte[StaticSticker.MaxBytes + 2];
webp.CopyTo(oversized, 0);
System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(oversized.AsSpan(4), oversized.Length - 8);
Check(StickerDecoder.Decode(sticker, oversized) == null);
var animated = (byte[])webp.Clone();
"VP8X"u8.CopyTo(animated.AsSpan(12));
animated[20] |= 2;
Check(StickerDecoder.Decode(sticker, animated) == null);
Check(StickerDecoder.Decode(sticker with { Width = 513 }, Encode(513, false)) == null);
Check(StickerDecoder.Decode(sticker with { Height = 3 }, webp) == null);
var invalid = (byte[])webp.Clone();
invalid.AsSpan(12).Clear();
Check(StickerDecoder.Decode(sticker, invalid) == null);
string root = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N"));
string database = Path.Combine(root, "database");
string files = Path.Combine(root, "files");
SKBitmap Load(string path) => StickerDecoder.DecodeFile(database, files, sticker, path);
string Sample(string parent, string folder)
{
    string path = Path.Combine(Directory.CreateDirectory(Path.Combine(parent, folder)).FullName, "sample.webp");
    File.WriteAllBytes(path, webp);
    return path;
}
try
{
    foreach (string parent in new[] { database, files })
    {
        string path = Sample(parent, "stickers");
        using (var loaded = Load(path))
            Check(loaded?.GetPixel(1, 0).Alpha == 128);
        Check(Load(Sample(parent, "thumbnails")) == null);
        Check(Load(Sample(parent, "photos")) == null);
        Check(Load(Sample(parent, "stickers/nested")) == null);
        Check(Load(path + "::$DATA") == null);
        using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Check(Load(path) == null);
        File.WriteAllBytes(path, oversized);
        Check(Load(path) == null);
        File.WriteAllBytes(path, webp[..20]);
        Check(Load(path) == null);
        File.Delete(path);
        Check(Load(path) == null);
    }
    Check(Load(Sample(root, "other/files/stickers")) == null);
    Check(Load("stickers/sample.webp") == null && Load(null) == null);
}
finally
{
    if (Directory.Exists(root)) Directory.Delete(root, true);
}
Console.WriteLine("Static WebP alpha, dimensions, format, corruption, size and profile directory checks passed.");
