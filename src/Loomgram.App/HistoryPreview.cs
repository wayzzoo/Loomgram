#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using Loom;
using Loomgram.Telegram;
using SkiaSharp;
using Microsoft.UI.Xaml.Controls;
using Windows.Media.Editing;
using Windows.Media.Playback;
using Colors = Microsoft.UI.Colors;

namespace Loomgram;

internal sealed class HistoryPreview : ILoomContents, ILoomImages, IDisposable
{
    private readonly Dictionary<string, SKBitmap> images = new();
    private readonly ChatSnapshot snapshot;

    internal string PageName { get; }

    private HistoryPreview(bool requiresDrawnPage)
    {
        const string drawn = "history-preview.loomp";
        PageName = requiresDrawnPage || File.Exists(Path.Combine(AppContext.BaseDirectory, drawn))
            ? drawn : "chats.loomp";
        ChatRow[] chats = [Chat(101, "Тестовая переписка", 80), Chat(102, "Короткий диалог", 6),
            Chat(103, "Фотографии", 3), Chat(104, "Видео", 2),
            Chat(105, "Тестовая группа", 8) with { Group = true, Status = "1234 участника" },
            Chat(106, "Аудио", 1),
            Chat(107, "Альбомы", 2), Chat(108, "Документы", 1)];
        snapshot = new ChatSnapshot([new FolderRow(0, "Все чаты", 0)], 0, chats, 0,
            [], [], 0, "", [], new CallPage([], true, false, false), null, 0);
    }

    internal static MainWindow Open(long chat = 101, bool check = false)
    {
        // The scripted events and media fixtures only exist in the generated page.
        var fixture = new HistoryPreview(check || chat is not (101 or 105));
        var window = new MainWindow(preview: fixture);
        window.Display(fixture.snapshot);
        window.PreviewHistory(fixture.Select(chat));
        if (check) window.CheckHistory(chat);
        return window;
    }

    private static ChatRow Chat(long id, string name, int count) =>
        new(id, name, 0, Message(id, count), 0, false, false, count - 2, Status: "Демо");

    private static MessageRow Message(long chat, int id)
    {
        bool mine = chat == 105 ? id is 4 or 8 : id % 2 == 0;
        string author = chat != 105 ? "" : mine ? "Вы" : id <= 3 ? "Анна" : "Максим";
        string text = (chat, id) switch
        {
            (102, _) => $"Второй диалог · {id}",
            (103, 1) => "Фото",
            (103, 2) => "Подпись над изображением",
            (103, 3) => "Подпись под изображением",
            (104, 1) => "Видео",
            (104, 2) => "Видеосообщение",
            (106, _) => "Тестовая запись",
            (107, 1) => "Две фотографии",
            (107, 2) => "Четыре фотографии",
            (108, _) => "preview-photo.png",
            (_, 77) => "Проверим, как ведёт себя длинное сообщение при изменении ширины окна. " +
                "Время и галочки должны оставаться справа, а текст — переноситься на следующую строку.",
            (_, 78) => "Вижу две галочки.",
            (_, 79) => "А после редактирования?",
            (_, 80) => "Всё на месте.",
            _ => $"Строка {id} · " + (mine ? "Исходящее сообщение" : "Входящее сообщение")
        };
        var start = chat == 101 ? new DateTimeOffset(DateTime.Today).AddMinutes(-72) :
            new DateTimeOffset(DateTime.Today).AddHours(10);
        return new MessageRow(id, text, start.AddMinutes(id),
            mine, mine ? 1 : chat == 105 ? (id <= 3 ? 11 : 13) : chat,
            chat == 103 ? new Still(1, 200, 150, id == 1 ? "" : text, id == 2) :
                chat == 107 ? new Still(1, 200, 150, text, false) : null,
            false, "", chat == 101 && id == 79 ? 12 : 0, Author: author, Edited: id % 10 == 9,
            UnreadStart: chat == 101 && id == 77,
            Playback: chat == 106 ? new PlaybackInfo(PlaybackKind.Audio, 4, 8, 0, 0) : chat != 104 ? null : id == 1
                ? new PlaybackInfo(PlaybackKind.Video, 2, 3, 320, 180)
                : new PlaybackInfo(PlaybackKind.Round, 3, 3, 240, 240));
    }

    internal ChatSnapshot Select(long id)
    {
        StopAudio();
        var chat = Array.Find(snapshot.Chats, c => c.Id == id);
        if (chat == null) return snapshot;
        var messages = new MessageRow[checked((int)chat.Preview.Id)];
        for (int i = 0; i < messages.Length; i++) messages[i] = Message(id, i + 1);
        return snapshot with { Chat = id, History = messages };
    }

    public unsafe bool TryImage(ReadOnlySpan<byte> name, out LoomPixels pixels)
    {
        pixels = default;
        string key = name.SequenceEqual("chatMusicPlaceholder"u8) ? "music" :
            name.SequenceEqual("preview-avatar"u8) ? "avatar" :
            name.SequenceEqual("preview-photo"u8) ? "photo" :
            name.SequenceEqual("chatReadMarkOutBubble1"u8) ? "check1" :
            name.SequenceEqual("chatReadMarkOutBubble2"u8) ? "check2" : null;
        if (key == null) return false;
        if (key is "photo" or "avatar" && !images.ContainsKey(key))
        {
            using var decoded = SKBitmap.Decode(Path.Combine(AppContext.BaseDirectory, "preview-photo.png"));
            if (decoded == null) return false;
            if (key == "photo") images.Add(key, decoded.Copy(SKColorType.Bgra8888));
            else
            {
                var avatar = new SKBitmap(72, 72, SKColorType.Bgra8888, SKAlphaType.Premul);
                using var canvas = new SKCanvas(avatar);
                canvas.Clear(SKColors.Transparent);
                using var circle = new SKPath();
                circle.AddCircle(36, 36, 36);
                canvas.ClipPath(circle, SKClipOperation.Intersect, true);
                float side = Math.Min(decoded.Width, decoded.Height);
                canvas.DrawBitmap(decoded, SKRect.Create((decoded.Width - side) / 2,
                    (decoded.Height - side) / 2, side, side), SKRect.Create(72, 72));
                images.Add(key, avatar);
            }
        }
        if (!images.TryGetValue(key, out var bitmap))
        {
            string data = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, key + ".path"));
            using var path = SKPath.ParseSvgPathData(data);
            path.FillType = SKPathFillType.EvenOdd;
            using var paint = new SKPaint { IsAntialias = true, Color = new SKColor(0x61, 0xb6, 0xf9) };
            int side = key == "music" ? 120 : 36;
            bitmap = new SKBitmap(side, side, SKColorType.Bgra8888, SKAlphaType.Premul);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);
            canvas.Scale(3);
            if (key == "music")
            {
                // Appearance.swift: centered 18x22 album glyph on a 40-point disk.
                canvas.DrawCircle(20, 20, 20, paint);
                paint.Color = SKColors.White;
                canvas.Translate(11, 9);
                canvas.Scale(18f / 93, 22f / 114);
            }
            canvas.DrawPath(path, paint);
            images.Add(key, bitmap);
        }
        pixels = new LoomPixels { Pixels = (void*)bitmap.GetPixels(), Width = (uint)bitmap.Width,
            Height = (uint)bitmap.Height, Stride = (uint)bitmap.RowBytes };
        return true;
    }

    private MediaPlayer audio;
    private Microsoft.UI.Dispatching.DispatcherQueueTimer audioTimer;

    internal void Audio(string action, Action<string, long> publish)
    {
        try
        {
            if (audio == null)
            {
                if (action != "open") return;
                audio = new MediaPlayer { IsMuted = true, CommandManager = { IsEnabled = false } };
                audio.Source = Windows.Media.Core.MediaSource.CreateFromUri(
                    new Uri(Path.Combine(AppContext.BaseDirectory, "preview-audio.wav")));
                audioTimer = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread().CreateTimer();
                audioTimer.Interval = TimeSpan.FromMilliseconds(200);
                audioTimer.Tick += (_, _) =>
                {
                    if (audio == null) return;
                    var state = audio.PlaybackSession;
                    bool playing = state.PlaybackState == MediaPlaybackState.Playing;
                    long seconds = (long)state.Position.TotalSeconds;
                    if (seconds >= 8 || state.PlaybackState == MediaPlaybackState.None)
                    {
                        StopAudio();
                        publish("", 0);
                        return;
                    }
                    publish(playing ? "playing" : "paused", seconds);
                    if (state.PlaybackState == MediaPlaybackState.Paused) audioTimer?.Stop();
                };
                audioTimer.Start();
                audio.Play();
            }
            else
            {
                if (action == "seek") audio.PlaybackSession.Position = TimeSpan.FromSeconds(5);
                else if (audio.PlaybackSession.PlaybackState == MediaPlaybackState.Playing) audio.Pause();
                else audio.Play();
                audioTimer.Start();
            }
        }
        catch (Exception ex)
        {
            StopAudio();
            System.Diagnostics.Debug.WriteLine($"Audio preview unavailable: {ex.HResult}");
        }
    }

    private void StopAudio()
    {
        audioTimer?.Stop();
        audioTimer = null;
        audio?.Dispose();
        audio = null;
    }

    private readonly Dictionary<ulong, Clip> clips = new();

    private sealed class Clip : IDisposable
    {
        private readonly MediaComposition composition = new();

        internal readonly ChatVideoPlayer Video;
        internal readonly string Name;

        internal bool Visible;

        internal Clip(string name)
        {
            Name = name;
            Video = new ChatVideoPlayer(name == "round");

            try
            {
                Video.Player.IsMuted = true;
                Video.Player.IsLoopingEnabled = true;

                foreach (var color in new[]
                {
                    Colors.CornflowerBlue,
                    Colors.OrangeRed,
                    Colors.SeaGreen
                })
                {
                    composition.Clips.Add(
                        MediaClip.CreateFromColor(color, TimeSpan.FromSeconds(1))
                    );
                }

                Video.SetSource(
                    Windows.Media.Core.MediaSource.CreateFromMediaStreamSource(
                        composition.GeneratePreviewMediaStreamSource(320, 180)
                    )
                );

                Video.Play();
            }
            catch
            {
                Video.Dispose();
                throw;
            }
        }

        public void Dispose() => Video.Dispose();
    }

    public unsafe nint Make(LoomView view, LoomItem* item)
    {
        if (item->Content == null) return 0;
        var name = item->Content->Name.ToString();
        if (name is not ("video" or "round")) return 0;
        try
        {
            var clip = new Clip(name);
            clips.Add(item->Id, clip);
            return LoomView.ToNative(clip.Video.Host);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Preview media unavailable: {ex.HResult}");
            return 0;
        }
    }

    public unsafe bool Change(LoomView view, LoomItem* item) => item->Content != null &&
        clips.TryGetValue(item->Id, out var clip) && clip.Name == item->Content->Name.ToString();

    public void Drop(LoomView view, ulong item)
    {
        if (clips.Remove(item, out var clip)) clip.Dispose();
    }

    public void Playable(LoomView view, ulong item, bool playable)
    {
        if (!clips.TryGetValue(item, out var clip))
            return;

        clip.Visible = playable;

        try
        {
            clip.Video.SetVisible(playable);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Preview playback unavailable: {ex.HResult}");
        }
    }

    internal void ToggleRound()
    {
        foreach (var clip in clips.Values)
        {
            if (clip.Name != "round" || !clip.Visible)
                continue;

            try
            {
                clip.Video.Toggle();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Preview playback unavailable: {ex.HResult}");
            }
        }
    }
    public unsafe bool Measure(LoomMeasure* what, out LoomPoint size) { size = default; return false; }

    public void Dispose()
    {
        StopAudio();
        foreach (var clip in clips.Values) clip.Dispose();
        clips.Clear();
        foreach (var image in images.Values) image.Dispose();
        images.Clear();
    }
}
#endif
