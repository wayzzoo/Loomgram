using System;
using System.Buffers.Binary;
using Loomgram.Telegram;
using SkiaSharp;

namespace Loomgram;

internal static class StickerDecoder
{
    // The caller owns the returned bitmap. No path or photo cache access here.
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
