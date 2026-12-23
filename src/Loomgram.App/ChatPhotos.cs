using System;
using System.Collections.Generic;
using System.IO;
using Loom;
using Loomgram.Telegram;
using Microsoft.UI.Dispatching;
using Ellipse = Microsoft.UI.Xaml.Shapes.Ellipse;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Buffers.Text;
using System.Threading;
using System.Threading.Tasks;
using SkiaSharp;

namespace Loomgram;

internal sealed class ChatPhotos(Action<int, Action<string>> download, TelegramProfile profile) : ILoomContents, ILoomImages, IDisposable
{
    private readonly DispatcherQueue queue = DispatcherQueue.GetForCurrentThread();
    private readonly HashSet<string> directories = new(StringComparer.OrdinalIgnoreCase)
    {
        Path.Combine(profile.Database, "profile_photos"),
        Path.Combine(profile.Files, "profile_photos"),
        Path.Combine(profile.Database, "thumbnails"),
        Path.Combine(profile.Files, "thumbnails"),
        Path.Combine(profile.Files, "photos")
    };
    private readonly Dictionary<ulong, (int File, ImageBrush Brush)> visible = new();
    private readonly HashSet<int> pending = new();
    private readonly Dictionary<int, SKBitmap> previews = new();
    private readonly LinkedList<int> recent = new();
    private readonly HashSet<int> loading = new();
    private readonly SemaphoreSlim decoder = new(1);
    private volatile bool closed;
    internal Action<LoomArgument> ImagesChanged;

    public unsafe bool TryImage(ReadOnlySpan<byte> name, out LoomPixels pixels)
    {
        pixels = default;
        if (closed || !queue.HasThreadAccess || !(name.StartsWith("still:"u8) || name.StartsWith("ready:"u8)) ||
            !Utf8Parser.TryParse(name[6..], out int file, out int used) || used != name.Length - 6 || file <= 0)
            return false;
        if (!previews.TryGetValue(file, out var bitmap))
        {
            if (loading.Add(file))
                download(file, path => _ = LoadStill(file, path));
            return false;
        }
        if (recent.First.Value != file)
        {
            recent.Remove(file);
            recent.AddFirst(file);
        }
        // Presenter copies BGRA pixels synchronously; eviction also runs on the UI thread.
        pixels = new LoomPixels { Pixels = (void*)bitmap.GetPixels(), Width = (uint)bitmap.Width,
            Height = (uint)bitmap.Height, Stride = (uint)bitmap.RowBytes };
        return true;
    }

    private async Task LoadStill(int file, string path)
    {
        SKBitmap bitmap = null;
        try
        {
            await decoder.WaitAsync().ConfigureAwait(false);
            try { if (!closed) bitmap = await Task.Run(() => Decode(path)).ConfigureAwait(false); }
            finally { decoder.Release(); }
        }
        catch (Exception) { /* Missing or invalid previews stay unavailable. */ }
        if (!queue.TryEnqueue(() =>
        {
            loading.Remove(file);
            if (closed || bitmap == null) { bitmap?.Dispose(); return; }
            previews.Add(file, bitmap);
            recent.AddFirst(file);
            while (recent.Count > 16)
            {
                previews.Remove(recent.Last.Value, out var old);
                recent.RemoveLast();
                old.Dispose();
            }
            var ids = new LoomArgument[recent.Count];
            int i = 0;
            foreach (int id in recent) ids[i++] = (long)id;
            ImagesChanged?.Invoke(LoomArgument.List(ids));
        })) bitmap?.Dispose();
    }

    private SKBitmap Decode(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        string full = Path.GetFullPath(path);
        if (!directories.Contains(Path.GetDirectoryName(full))) return null;
        using var input = File.OpenRead(full);
        if (input.Length is <= 0 or > 4 * 1024 * 1024) return null;
        using var codec = SKCodec.Create(input);
        if (codec == null || codec.Info.Width is <= 0 or > 4096 || codec.Info.Height is <= 0 or > 4096)
            return null;
        var source = codec.Info;
        int side = Math.Max(source.Width, source.Height);
        var size = codec.GetScaledDimensions(Math.Min(1f, 800f / side));
        using var raw = SKBitmap.Decode(codec, new SKImageInfo(size.Width, size.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
        if (raw == null) return null;
        float scale = Math.Min(1f, 800f / Math.Max(raw.Width, raw.Height));
        var info = raw.Info.WithSize(Math.Max(1, (int)Math.Round(raw.Width * scale)), Math.Max(1, (int)Math.Round(raw.Height * scale)));
        return raw.Resize(info, new SKSamplingOptions(SKFilterMode.Linear));
    }

    public void Dispose()
    {
        closed = true;
        ImagesChanged = null;
        foreach (var bitmap in previews.Values) bitmap.Dispose();
        previews.Clear();
        recent.Clear();
    }

    private static unsafe int FileId(LoomItem* item)
    {
        string key = item->Content == null ? "" : item->Content->Name.ToString();
        return key.StartsWith("photo:", StringComparison.Ordinal) &&
            int.TryParse(key.AsSpan(6), out int file) && file > 0 ? file : 0;
    }

    public unsafe nint Make(LoomView view, LoomItem* item)
    {
        int file = FileId(item);
        if (file == 0) return 0;
        var brush = new ImageBrush { Stretch = Stretch.UniformToFill };
        var image = new Ellipse { IsHitTestVisible = false, Fill = brush };
        visible[item->Id] = (file, brush);
        if (pending.Add(file))
            download(file, path => queue.TryEnqueue(() => Apply(file, path)));
        return LoomView.ToNative(image);
    }

    private void Apply(int file, string path)
    {
        pending.Remove(file);
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            var full = Path.GetFullPath(path);
            if (!directories.Contains(Path.GetDirectoryName(full)) || !File.Exists(full)) return;
            BitmapImage source = null;
            foreach (var row in visible.Values)
                if (row.File == file)
                    row.Brush.ImageSource = source ??= new BitmapImage { DecodePixelWidth = 128, UriSource = new Uri(full) };
        }
        catch (Exception) { /* Keep initials when a cached file becomes unavailable. */ }
    }

    public unsafe bool Change(LoomView view, LoomItem* item) =>
        visible.TryGetValue(item->Id, out var row) && row.File == FileId(item);
    public void Drop(LoomView view, ulong item) => visible.Remove(item);
    public void Playable(LoomView view, ulong item, bool playable) { }
    public unsafe bool Measure(LoomMeasure* what, out LoomPoint size) { size = default; return false; }
}
