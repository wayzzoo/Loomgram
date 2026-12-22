using System;
using System.Collections.Generic;
using System.IO;
using Loom;
using Loomgram.Telegram;
using Microsoft.UI.Dispatching;
using Ellipse = Microsoft.UI.Xaml.Shapes.Ellipse;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace Loomgram;

internal sealed class ChatPhotos(Action<int, Action<string>> download, TelegramProfile profile) : ILoomContents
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
    private readonly Dictionary<ulong, (int File, ImageBrush Brush, bool Still)> visible = new();
    private readonly HashSet<int> pending = new();

    private static unsafe int FileId(LoomItem* item)
    {
        string key = item->Content == null ? "" : item->Content->Name.ToString();
        return (key.StartsWith("photo:", StringComparison.Ordinal) || key.StartsWith("still:", StringComparison.Ordinal)) &&
            int.TryParse(key.AsSpan(6), out int file) && file > 0 ? file : 0;
    }

    public unsafe nint Make(LoomView view, LoomItem* item)
    {
        int file = FileId(item);
        if (file == 0) return 0;
        bool still = item->Content->Name.ToString().StartsWith("still:", StringComparison.Ordinal);
        var brush = new ImageBrush { Stretch = still ? Stretch.Uniform : Stretch.UniformToFill };
        object image = still ? new Microsoft.UI.Xaml.Controls.Border { IsHitTestVisible = false, Background = brush } :
            new Ellipse { IsHitTestVisible = false, Fill = brush };
        visible[item->Id] = (file, brush, still);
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
            BitmapImage source = null, preview = null;
            foreach (var row in visible.Values)
                if (row.File == file)
                    row.Brush.ImageSource = row.Still
                        ? (preview ??= new BitmapImage { UriSource = new Uri(full) })
                        : (source ??= new BitmapImage { DecodePixelWidth = 128, UriSource = new Uri(full) });
        }
        catch (Exception) { /* Keep initials when a cached file becomes unavailable. */ }
    }

    public unsafe bool Change(LoomView view, LoomItem* item) =>
        visible.TryGetValue(item->Id, out var row) && row.File == FileId(item) &&
        row.Still == item->Content->Name.ToString().StartsWith("still:", StringComparison.Ordinal);
    public void Drop(LoomView view, ulong item) => visible.Remove(item);
    public void Playable(LoomView view, ulong item, bool playable) { }
    public unsafe bool Measure(LoomMeasure* what, out LoomPoint size) { size = default; return false; }
}
