using System;
using System.Buffers.Binary;
using System.IO;
using Loomgram.Telegram;
using SkiaSharp;

namespace Loomgram;

internal static class StickerDecoder
{
    // TDLib stores stickers in its secure directory, which can be either profile root.
    internal static SKBitmap DecodeFile(string database, string files, StaticSticker sticker, string path)
    {
        if (sticker == null || string.IsNullOrEmpty(path) || !Path.IsPathFullyQualified(path)) return null;
        try
        {
            string full = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(full);
            if (!string.Equals(directory, Path.Combine(database, "stickers"), StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(directory, Path.Combine(files, "stickers"), StringComparison.OrdinalIgnoreCase))
                return null;
            if (Path.GetFileName(full).Contains(':') ||
                ((File.GetAttributes(Path.GetDirectoryName(directory)) | File.GetAttributes(directory) |
                  File.GetAttributes(full)) & FileAttributes.ReparsePoint) != 0) return null;

            using var input = File.OpenRead(full);
            long length = input.Length;
            if (length is < 21 or > StaticSticker.MaxBytes) return null;
            var bytes = new byte[(int)length];
            input.ReadExactly(bytes);
            return Decode(sticker, bytes);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    // The caller owns the returned bitmap.
    internal static SKBitmap Decode(StaticSticker sticker, ReadOnlySpan<byte> bytes)
    {
        if (sticker == null || bytes.Length is < 21 or > StaticSticker.MaxBytes ||
            !bytes[..4].SequenceEqual("RIFF"u8) || !bytes[8..12].SequenceEqual("WEBP"u8) ||
            BinaryPrimitives.ReadUInt32LittleEndian(bytes[4..]) != bytes.Length - 8)
            return null;
        // Even a single-frame animated WebP has the VP8X animation flag.
        if (bytes[12..16].SequenceEqual("VP8X"u8) && (bytes[20] & 2) != 0) return null;

        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        if (codec == null || codec.EncodedFormat != SKEncodedImageFormat.Webp ||
            codec.Info.Width is <= 0 or > StaticSticker.MaxSide ||
            codec.Info.Height is <= 0 or > StaticSticker.MaxSide ||
            codec.Info.Width != sticker.Width || codec.Info.Height != sticker.Height ||
            codec.FrameCount > 1) return null;

        var info = new SKImageInfo(sticker.Width, sticker.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap(info);
        if (codec.GetPixels(info, bitmap.GetPixels()) == SKCodecResult.Success) return bitmap;
        bitmap.Dispose();
        return null;
    }
}
