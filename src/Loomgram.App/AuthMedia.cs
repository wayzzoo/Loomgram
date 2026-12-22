using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Xml.Linq;
using Loom;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using SkiaSharp;
using SkiaSharp.Skottie;

namespace Loomgram;

internal sealed unsafe class AuthMedia(Action failed) : ILoomContents
{
    private readonly Dictionary<ulong, Layer> layers = new();
    private string token;

    public void SetToken(string value)
    {
        if (value == token) return;
        token = value;
        foreach (var layer in layers.Values)
            if (layer.Name == "authQr") layer.Draw(token);
    }

    public nint Make(LoomView view, LoomItem* item)
    {
        if (item->Content == null) return 0;
        try
        {
            var layer = new Layer(item->Content->Name.ToString(), failed);
            layers.Add(item->Id, layer);
            layer.Draw(token);
            return LoomView.ToNative(layer.Image);
        }
        catch (Exception)
        {
            Drop(view, item->Id);
            failed();
            return 0;
        }
    }

    public bool Change(LoomView view, LoomItem* item) => item->Content != null &&
        layers.TryGetValue(item->Id, out var layer) && layer.Name == item->Content->Name.ToString();

    public void Drop(LoomView view, ulong item)
    {
        if (layers.Remove(item, out var layer)) layer.Dispose();
    }

    public void Playable(LoomView view, ulong item, bool playable) { }
    public bool Measure(LoomMeasure* what, out LoomPoint size) { size = default; return false; }

    private sealed class Layer : IDisposable
    {
        private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "ui", "screens", "telegram", "auth");
        private readonly SKBitmap bitmap;
        private readonly WriteableBitmap output;
        private readonly Animation animation;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly DispatcherTimer timer;
        private readonly Action failed;
        public string Name { get; }
        public Image Image { get; } = new() { IsHitTestVisible = false };

        public Layer(string name, Action failed)
        {
            Name = name;
            this.failed = failed;
            int pixels = name switch
            {
                "authQr" => 420,
                "auth:qr-airplane" => 80,
                "lottie:keychain:once" => 280,
                "Icon_Eye_Off" or "Icon_Eye_On" => 36,
                _ => throw new InvalidDataException()
            };
            if (name is "auth:qr-airplane" or "lottie:keychain:once")
            {
                using var file = File.OpenRead(Path.Combine(Folder,
                    name == "auth:qr-airplane" ? "login_airplane.tgs" : "keychain.tgs"));
                using var gzip = new GZipStream(file, CompressionMode.Decompress);
                using var data = new MemoryStream();
                gzip.CopyTo(data);
                data.Position = 0;
                animation = Animation.Create(data) ?? throw new InvalidDataException();
                timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1 / animation.Fps) };
                timer.Tick += Tick;
                timer.Start();
            }
            bitmap = new SKBitmap(pixels, pixels, SKColorType.Bgra8888, SKAlphaType.Premul);
            output = new WriteableBitmap(pixels, pixels);
            Image.Source = output;
        }

        private void Tick(object sender, object args)
        {
            try { Draw(null); }
            catch (Exception) { timer.Stop(); failed(); }
        }

        public void Draw(string value)
        {
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);
            if (animation != null)
            {
                double duration = animation.Duration.TotalSeconds;
                double time = clock.Elapsed.TotalSeconds;
                if (Name == "auth:qr-airplane") time %= duration;
                else if (time >= duration)
                {
                    time = duration - 1 / animation.Fps;
                    timer.Stop();
                }
                animation.SeekFrameTime(time);
                animation.Render(canvas, SKRect.Create(bitmap.Width, bitmap.Height));
            }
            else if (Name == "authQr")
            {
                if (value != null) AuthQrImage.Draw(canvas, bitmap.Width, value);
            }
            else
            {
                var svg = XDocument.Load(Path.Combine(Folder, Name + ".svg"));
                var path = svg.Root.Descendants(XName.Get("path", svg.Root.Name.NamespaceName));
                using var shape = SKPath.ParseSvgPathData((string)System.Linq.Enumerable.Single(path).Attribute("d"));
                shape.FillType = SKPathFillType.EvenOdd;
                canvas.Scale(2);
                if (Name == "Icon_Eye_On")
                {
                    canvas.Translate(2.131569f, 13.47969f);
                    canvas.Scale(0.639956f, -0.639956f);
                }
                else
                {
                    canvas.Translate(0.5f, 0);
                    canvas.Scale(0.72688f);
                }
                using var paint = new SKPaint { Color = new SKColor(0xff8e8e93), IsAntialias = true };
                canvas.DrawPath(shape, paint);
            }
            canvas.Flush();
            using (var stream = output.PixelBuffer.AsStream()) stream.Write(bitmap.GetPixelSpan());
            output.Invalidate();
        }

        public void Dispose()
        {
            if (timer != null)
            {
                timer.Stop();
                timer.Tick -= Tick;
            }
            Image.Source = null;
            animation?.Dispose();
            bitmap.Dispose();
        }
    }
}
