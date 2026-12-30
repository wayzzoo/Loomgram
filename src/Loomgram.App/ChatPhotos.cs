using System;
using System.Collections.Generic;
using System.IO;
using Loom;
using Loomgram.Telegram;
using Microsoft.UI.Dispatching;
using System.Buffers.Text;
using System.Threading;
using System.Threading.Tasks;
using SkiaSharp;

namespace Loomgram;

internal sealed partial class ChatPhotos(Action<int, Action<string>> download,
    TelegramProfile profile,
    Action<long, int, Action<string>> downloadWallpaper = null,
    Action<long, long, PlaybackInfo, Action<string>> downloadPlayback = null) : ILoomContents, ILoomImages, IDisposable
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
    private readonly Dictionary<ulong, MenuIconAnimation> menuIcons = new();
    private readonly Dictionary<int, SKBitmap> previews = new();
    private readonly LinkedList<int> recent = new();
    private readonly HashSet<int> loading = new();
    private readonly record struct StillFailure(long Retry, long Length, long Modified);
    private readonly Dictionary<int, StillFailure> failedStills = new();
    private const int FailureLimit = 64;
    private const long RetryDelayMs = 30_000;
    private readonly Dictionary<int, SKBitmap> avatars = new();
    private readonly LinkedList<int> recentAvatars = new();
    private readonly HashSet<int> loadingAvatars = new();
    private const int AvatarCacheLimit = 96;
    private readonly SemaphoreSlim decoder = new(1);
    private volatile bool closed;
    internal Action<LoomArgument> ImagesChanged;
    internal Action<LoomArgument> AvatarsChanged;
    internal Action<LoomArgument> WallpaperChanged;
    private (long Chat, ChatWallpaper Photo) selected;
    private long revision;
    private SKBitmap wallpaper;

    private long playbackRevision;
    private long playbackChat;
    private long playbackMessage;
    private string playbackPath;
    private PlaybackInfo playbackSource;
    private ChatVoicePlayer voice;

    private ChatVideoPlayer player;
    private ulong playerItem;

    private long playerRevision;


    internal Action<LoomArgument> PlaybackChanged;

    internal void SelectWallpaper(ChatRow row)
    {
        if (closed || downloadWallpaper == null) return;
        var next = (row?.Id ?? 0, row?.Wallpaper);
        if (selected == next) return;
        if (selected.Chat != next.Item1)
            StopPlayback();
        selected = next;
        long ticket = ++revision;
        wallpaper?.Dispose();
        wallpaper = null;
        WallpaperChanged?.Invoke(LoomArgument.None);
        if (selected.Photo is { Blurred: false } photo)
            downloadWallpaper(selected.Chat, photo.File, path => _ = LoadWallpaper(ticket, path));
    }

    private async Task LoadWallpaper(long ticket, string path)
    {
        if (string.IsNullOrEmpty(path)) return;
        SKBitmap bitmap;
        await decoder.WaitAsync().ConfigureAwait(false);
        try
        {
            if (closed || ticket != Interlocked.Read(ref revision)) return;
            bitmap = await Task.Run(() => Decode(path, true)).ConfigureAwait(false);
        }
        catch (Exception) { return; }
        finally { decoder.Release(); }
        if (bitmap == null) return;
        if (!queue.TryEnqueue(() =>
        {
            if (closed || ticket != revision) { bitmap.Dispose(); return; }
            wallpaper = bitmap;
            WallpaperChanged?.Invoke(LoomArgument.Record(("chat", selected.Chat),
                ("pattern", $"wallpaper:{ticket}"), ("dim", (long)selected.Photo.DarkDimming),
                ("patternSize", LoomArgument.List([(long)bitmap.Width, (long)bitmap.Height]))));
        })) bitmap.Dispose();
    }

    private SKBitmap staged;
    private long stagedToken;
    internal void SetStaged(long token, SKBitmap bitmap)
    {
        staged?.Dispose();
        staged = bitmap;
        stagedToken = token;
    }

    public unsafe bool TryImage(ReadOnlySpan<byte> name, out LoomPixels pixels)
    {
        pixels = default;
        if (!closed && queue.HasThreadAccess && staged != null && name.StartsWith("stage:"u8) &&
            Utf8Parser.TryParse(name[6..], out long token, out int bytes) && bytes == name.Length - 6 && token == stagedToken)
        {
            pixels = new LoomPixels { Pixels = (void*)staged.GetPixels(), Width = (uint)staged.Width,
                Height = (uint)staged.Height, Stride = (uint)staged.RowBytes };
            return true;
        }
        if (!closed && queue.HasThreadAccess && name.StartsWith("wallpaper:"u8) &&
            Utf8Parser.TryParse(name[10..], out long ticket, out int length) && length == name.Length - 10 &&
            ticket == revision && wallpaper != null)
        {
            pixels = new LoomPixels
            {
                Pixels = (void*)wallpaper.GetPixels(),
                Width = (uint)wallpaper.Width,
                Height = (uint)wallpaper.Height,
                Stride = (uint)wallpaper.RowBytes
            };
            return true;
        }
        if (!closed && queue.HasThreadAccess &&
            (name.StartsWith("avatar:"u8) || name.StartsWith("loaded:"u8)) &&
            Utf8Parser.TryParse(name[7..], out int avatarFile, out int consumed) &&
            consumed == name.Length - 7 && avatarFile >0)
        {
            if (!avatars.TryGetValue(avatarFile, out var avatar))
            {
                if (loadingAvatars.Add(avatarFile))
                    download(avatarFile, path => _ = LoadAvatar(avatarFile, path));

                return false;
            }

            if (recentAvatars.First.Value != avatarFile)
            {
                recentAvatars.Remove(avatarFile);
                recentAvatars.AddFirst(avatarFile);
            }

            pixels = new LoomPixels
            {
                Pixels = (void*)avatar.GetPixels(),
                Width = (uint)avatar.Width,
                Height = (uint)avatar.Height,
                Stride = (uint)avatar.RowBytes
            };

            return true;
        }
        if (closed || !queue.HasThreadAccess || !(name.StartsWith("still:"u8) || name.StartsWith("ready:"u8)) ||
            !Utf8Parser.TryParse(name[6..], out int file, out int used) || used != name.Length - 6 || file <= 0)
            return false;
        if (!previews.TryGetValue(file, out var bitmap))
        {
            if (failedStills.TryGetValue(file, out var failure) && Environment.TickCount64 < failure.Retry)
                return false;
            failedStills.Remove(file);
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

    internal void FileCompleted(int file)
    {
        if (closed) return;
        queue.TryEnqueue(() =>
        {
            if (closed || !failedStills.Remove(file, out var previous) || !loading.Add(file)) return;
            // Revalidate eligibility on the store thread before reading the replacement.
            download(file, path => _ = LoadStill(file, path, previous));
        });
    }

    private async Task LoadStill(int file, string path, StillFailure previous = default)
    {
        SKBitmap bitmap = null;
        long length = 0, modified = 0;
        try
        {
            await decoder.WaitAsync().ConfigureAwait(false);
            try
            {
                if (!closed && !string.IsNullOrEmpty(path))
                    bitmap = await Task.Run(() =>
                    {
                        var info = new FileInfo(path);
                        if (!directories.Contains(info.DirectoryName) || !info.Exists) return null;
                        length = info.Length;
                        modified = info.LastWriteTimeUtc.Ticks;
                        if (previous.Retry > Environment.TickCount64 && previous.Length == length &&
                            previous.Modified == modified) return null;
#if DEBUG
                        stillDecodeAttempts++;
#endif
                        return Decode(path);
                    }).ConfigureAwait(false);
            }
            finally { decoder.Release(); }
        }
        catch (Exception) { /* Missing or invalid previews stay unavailable. */ }
        if (!queue.TryEnqueue(() =>
        {
            loading.Remove(file);
            if (closed) { bitmap?.Dispose(); return; }
            if (bitmap == null)
            {
                if (failedStills.Count >= FailureLimit)
                {
                    int oldest = 0;
                    long earliest = long.MaxValue;
                    foreach (var pair in failedStills)
                        if (pair.Value.Retry < earliest) (oldest, earliest) = (pair.Key, pair.Value.Retry);
                    failedStills.Remove(oldest);
                }
                failedStills[file] = previous.Retry > Environment.TickCount64 &&
                    previous.Length == length && previous.Modified == modified
                    ? previous : new StillFailure(Environment.TickCount64 + RetryDelayMs, length, modified);
                return;
            }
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

    private async Task LoadAvatar(int file, string path)
    {
        SKBitmap bitmap = null;
        try
        {
            await decoder.WaitAsync().ConfigureAwait(false);
            try
            {
                if (!closed)
                    bitmap = await Task.Run(() => Decode(path, avatar: true))
                        .ConfigureAwait(false);
            }
            finally
            {
                decoder.Release();
            }
        }
        catch (Exception)
        {
            // Keep initials when the avatar cannot be decoded :)
        }


        if (!queue.TryEnqueue(() =>
        {
            loadingAvatars.Remove(file);

            if (closed || bitmap == null)
            {
                bitmap?.Dispose();
                return;
            }

            avatars.Add(file, bitmap);
            recentAvatars.AddFirst(file);

            while (recentAvatars.Count > AvatarCacheLimit)
            {
                avatars.Remove(recentAvatars.Last.Value, out var old);
                recentAvatars.RemoveLast();
                old.Dispose();
            }

            var ids = new LoomArgument[recentAvatars.Count];
            int i = 0;
            foreach (int id in recentAvatars)
                ids[i++] = (long)id;

            AvatarsChanged?.Invoke(LoomArgument.List(ids));
        })) bitmap?.Dispose();
    }

    private SKBitmap Decode(string path, bool background = false, bool avatar = false)
    {
        if (string.IsNullOrEmpty(path)) return null;
        string full = Path.GetFullPath(path);
        string directory = Path.GetDirectoryName(full);
        if (background)
        {
            if (!string.Equals(directory, Path.Combine(profile.Files, "wallpapers"), StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(directory, Path.Combine(profile.Database, "wallpapers"), StringComparison.OrdinalIgnoreCase))
                return null;
            if (((File.GetAttributes(full) | File.GetAttributes(directory)) & FileAttributes.ReparsePoint) != 0)
                return null;
        }
        else if (!directories.Contains(directory)) return null;
        using var input = File.OpenRead(full);
        if (input.Length is <= 0 or > 4 * 1024 * 1024) return null;
        using var codec = SKCodec.Create(input);
        if (codec == null || codec.Info.Width is <= 0 or > 4096 || codec.Info.Height is <= 0 or > 4096)
            return null;
        var source = codec.Info;
        if (background && codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
            return null;
        float limit = background ? 1920f : avatar ? 128f : 800f;
        int side = Math.Max(source.Width, source.Height);
        var size = codec.GetScaledDimensions(Math.Min(1f, limit / side));
        using var raw = SKBitmap.Decode(codec, new SKImageInfo(size.Width, size.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
        if (raw == null) return null;
        float scale = Math.Min(1f, limit / Math.Max(raw.Width, raw.Height));
        var info = raw.Info.WithSize(Math.Max(1, (int)Math.Round(raw.Width * scale)), Math.Max(1, (int)Math.Round(raw.Height * scale)));
        return raw.Resize(info, new SKSamplingOptions(SKFilterMode.Linear));
    }

    internal void ReconcilePlayback(ChatRow current, MessageRow[] history, bool historyChanged)
    {
        if (playbackSource == null) return;
        if (!historyChanged && current?.Id == playbackChat &&
            (playbackSource.Kind != PlaybackKind.Voice || !current.Protected)) return;
        var row = Array.Find(history, message => message.Id == playbackMessage);
        if (current?.Id != playbackChat || !ReferenceEquals(row?.Playback, playbackSource) ||
            (playbackSource.Kind == PlaybackKind.Voice && (current.Protected || row.Protected)))
            StopPlayback();
    }

    internal void TogglePlayback(long chatId, long messageId, PlaybackInfo source)
    {
        if (closed || selected.Chat != chatId || source == null || source.Kind == PlaybackKind.Audio)
            return;

        if (playbackChat == chatId &&
            playbackMessage == messageId &&
            ReferenceEquals(playbackSource, source))
        {
            if (voice != null)
            {
                try { voice.Toggle(); }
                catch (Exception) { StopPlayback(); }
            }
            else player?.Toggle();

            return;
        }

        if (downloadPlayback == null || chatId == 0 || messageId == 0) return;

        StopPlayback();

        long ticket = ++playbackRevision;

        playbackChat = chatId;
        playbackMessage = messageId;
        playbackSource = source;
        bool round = source.Kind == PlaybackKind.Round;

        downloadPlayback(chatId, messageId, source, path =>
        {
            bool valid = source.Kind == PlaybackKind.Voice ? !string.IsNullOrEmpty(path) : IsPlaybackFile(path, round);

            queue.TryEnqueue(() =>
            {
                if (closed || ticket != playbackRevision ||
                    selected.Chat != chatId)
                    return;

                if (!valid)
                {
                    StopPlayback();
                    return;
                }

                if (source.Kind == PlaybackKind.Voice)
                {
                    try
                    {
                        voice = new ChatVoicePlayer();
                        voice.Finished += _ => queue.TryEnqueue(() =>
                        {
                            if (!closed && ticket == playbackRevision) StopPlayback();
                        });
                        if (voice.Open(profile.Files, path)) voice.Toggle();
                        else StopPlayback();
                    }
                    catch (Exception) { StopPlayback(); }
                    return;
                }

                playbackPath = path;

                PlaybackChanged?.Invoke(LoomArgument.Record(
                    ("chat", chatId),
                    ("message", messageId),
                    ("round", round),
                    ("revision", ticket)
                ));
            });
        });
    }

    internal void StopPlayback()
    {
        ++playbackRevision;
        ReleasePlayer();

        playbackChat = 0;
        playbackMessage = 0;
        playbackPath = null;
        playbackSource = null;
        voice?.Dispose();
        voice = null;

        PlaybackChanged?.Invoke(LoomArgument.None);
    }

    private bool IsPlaybackFile(string path, bool round)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        try
        {
            string full = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(full);

            string expected = Path.Combine(
                profile.Files,
                round ? "video_notes" : "videos"
            );

            if (!string.Equals(
                directory,
                expected,
                StringComparison.OrdinalIgnoreCase))
                return false;

            if (!File.Exists(full))
                return false;

            if (((File.GetAttributes(full) |
                  File.GetAttributes(directory)) &
                  FileAttributes.ReparsePoint) != 0)
                return false;

            return new FileInfo(full).Length > 0;
        }
        catch (Exception)
        {
            return false;
        }
    }
    public void Dispose()
    {
        closed = true;
        SetStaged(0, null);
        foreach (var icon in menuIcons.Values) icon.Dispose();
        menuIcons.Clear();
        PlaybackChanged = null;
        StopPlayback();
        ImagesChanged = null;
        WallpaperChanged = null;
        wallpaper?.Dispose();
        wallpaper = null;
        foreach (var bitmap in previews.Values) bitmap.Dispose();
        previews.Clear();
        failedStills.Clear();
        recent.Clear();
        AvatarsChanged = null;
        foreach (var bitmap in avatars.Values) bitmap.Dispose();
        avatars.Clear();
        recentAvatars.Clear();
        loadingAvatars.Clear();
    }


    private nint MakePlayer(ulong item)
    {
        if (closed || player != null ||
            string.IsNullOrEmpty(playbackPath))
            return 0;

        long ticket = playbackRevision;

        try
        {
            player = new ChatVideoPlayer(playbackSource.Kind == PlaybackKind.Round);
            playerItem = item;
            playerRevision = ticket;

            player.Player.MediaFailed += (sender, _) =>
                queue.TryEnqueue(() =>
                {
                    if (!closed && ticket == playbackRevision &&
                        ReferenceEquals(sender, player?.Player))
                        StopPlayback();
                });

            player.Player.MediaEnded += (sender, _) =>
                queue.TryEnqueue(() =>
                {
                    if (!closed && ticket == playbackRevision &&
                        ReferenceEquals(sender, player?.Player))
                        StopPlayback();
                });


            var source = Windows.Media.Core.MediaSource
                .CreateFromUri(new Uri(playbackPath));

            player.SetSource(source);
            player.Play();

            return LoomView.ToNative(player.Host);
        }
        catch (Exception)
        {
            ReleasePlayer();

            queue.TryEnqueue(() =>
            {
                if (!closed && player == null && ticket == playbackRevision)
                    StopPlayback();
            });
            return 0;
        }
    }

    private void ReleasePlayer()
    {
        var previous = player;

        player = null;
        playerItem = 0;
        playerRevision = 0;

        previous?.Dispose();
    }

    public unsafe nint Make(LoomView view, LoomItem* item)
    {
        if (item->Content == null || closed)
            return 0;

        string name = item->Content->Name.ToString();

        if (MenuIconFrames.TryParse(name, out var key, out bool hot))
        {
            try
            {
                var icon = new MenuIconAnimation(key);
                menuIcons[item->Id] = icon;
                icon.Update(hot, item->Content->Tint);
                return LoomView.ToNative(icon.Image);
            }
            catch (Exception)
            {
                if (menuIcons.Remove(item->Id, out var failed)) failed.Dispose();
                return 0;
            }
        }

        if (name == $"playback:{playbackRevision}")
            return MakePlayer(item->Id);

        return 0;
    }

    public unsafe bool Change(LoomView view, LoomItem* item)
    {
        if (menuIcons.TryGetValue(item->Id, out var icon))
        {
            if (item->Content == null ||
                !MenuIconFrames.TryParse(item->Content->Name.ToString(), out var key, out bool hot) ||
                key != icon.Key) return false;
            try { icon.Update(hot, item->Content->Tint); }
            catch (Exception) { return false; }
            return true;
        }

        if (player != null && item->Id == playerItem)
        {
            return item->Content != null &&
                playerRevision == playbackRevision &&
                item->Content->Name.ToString() ==
                    $"playback:{playerRevision}";
        }

        return false;
    }

    public void Drop(LoomView view, ulong item)
    {
        if (menuIcons.Remove(item, out var icon))
        {
            icon.Dispose();
            return;
        }
        if (player != null && item == playerItem)
        {
            long ticket = playerRevision;

            ReleasePlayer();

            queue.TryEnqueue(() =>
            {
                if (!closed && player == null &&
                    ticket == playbackRevision)
                    StopPlayback();
            });

            return;
        }

    }

    public void Playable(
        LoomView view,
        ulong item,
        bool playable)
    {
        if (menuIcons.TryGetValue(item, out var icon))
        {
            icon.SetPlayable(playable);
            return;
        }
        if (player == null || item != playerItem)
            return;

        player.SetVisible(playable);
    }
    public unsafe bool Measure(LoomMeasure* what, out LoomPoint size) { size = default; return false; }
}
