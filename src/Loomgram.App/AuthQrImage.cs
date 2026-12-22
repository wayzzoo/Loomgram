using System;
using QRCoder;
using SkiaSharp;

namespace Loomgram;

// Windows port of TelegramHelpers/QRCodeUtils/QRCodeGeometry.swift and QRCode.swift.
internal static class AuthQrImage
{
    public static void Draw(SKCanvas canvas, int pixels, string token)
    {
        string payload = token == "preview"
            ? "https://example.invalid/loomgram/qr-preview/00000000000000000000"
            : "tg://login?token=" + token;
        using var qr = QRCodeGenerator.GenerateQrCode(payload, QRCodeGenerator.ECCLevel.M);
        // Core Image includes one quiet module, QRCoder includes four.
        int size = qr.ModuleMatrix.Count - 6;
        int side = pixels / size;
        int padding = (pixels - side * size + 1) / 2;
        int cutout = size == 39 ? 11 : Math.Min(23, (int)Math.Round(size * 0.297) | 1);
        int start = (size - cutout) / 2, end = start + cutout - 1;
        bool At(int x, int y) => x >= 0 && y >= 0 && x < size && y < size &&
            !(x > start && x < end && y > start && y < end) && qr.ModuleMatrix[y + 3][x + 3];

        using var ink = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var white = new SKPaint { Color = SKColors.White, IsAntialias = true };
        canvas.Clear(SKColors.Transparent);
        float radius = pixels * 10f / 210;
        canvas.DrawRoundRect(SKRect.Create(pixels, pixels), radius, radius, white);
        for (int y = 0; y < size; ++y)
        for (int x = 0; x < size; ++x)
        {
            if ((y < 8 && (x < 8 || x > size - 9)) || (y > size - 9 && x < 8)) continue;
            bool filled = At(x, y);
            float left = padding + x * side, top = padding + y * side;
            float r = side / (filled ? 3f : 4f);
            var rect = SKRect.Create(left, top, side, side);
            if (filled) canvas.DrawRoundRect(rect, r, r, ink);
            for (int dy = -1; dy <= 1; dy += 2)
            for (int dx = -1; dx <= 1; dx += 2)
            {
                bool corner = filled ? At(x + dx, y) || At(x, y + dy) :
                    At(x + dx, y) && At(x, y + dy) && At(x + dx, y + dy);
                if (!corner) continue;
                canvas.DrawRect(SKRect.Create(left + (dx > 0 ? side - r : 0),
                    top + (dy > 0 ? side - r : 0), r, r), ink);
            }
            if (!filled) canvas.DrawRoundRect(rect, r, r, white);
        }

        float marker = MathF.Floor(6 * side * 1.05f);
        float dot = marker - side * 3;
        float near = padding + side, far = padding + (size - 2) * side - marker;
        foreach (var (x, y) in new[] { (near, near), (far, near), (near, far) })
        {
            ink.Style = SKPaintStyle.Stroke;
            ink.StrokeWidth = side;
            canvas.DrawRoundRect(SKRect.Create(x + side / 2f, y + side / 2f, marker, marker),
                marker / 3.5f, marker / 3.5f, ink);
            ink.Style = SKPaintStyle.Fill;
            canvas.DrawRoundRect(SKRect.Create(x + 2 * side, y + 2 * side, dot, dot),
                dot / 3.5f, dot / 3.5f, ink);
        }
    }
}
