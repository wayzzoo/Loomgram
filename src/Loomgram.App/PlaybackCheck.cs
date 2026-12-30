#if DEBUG
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Loomgram.Telegram;
using Windows.Media.Editing;
using Windows.Media.MediaProperties;
using Windows.Media.Playback;
using Windows.Media.Transcoding;
using Windows.Storage;

namespace Loomgram;

internal sealed partial class ChatPhotos
{
    internal static MainWindow CheckPlayback()
    {
        string root = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N"));
        var fixture = new TelegramProfile(root);
        var window = new MainWindow(preview: new ChatPhotos((_, _) => { }, fixture));
        window.AppWindow.Move(new Windows.Graphics.PointInt32(-16000, -16000));
        window.AppWindow.Show(false);
        window.DispatcherQueue.TryEnqueue(async () =>
        {
            try { await ExercisePlayers(fixture); }
            finally { Directory.Delete(root, true); }
            window.Close();
        });
        return window;
    }

    private static async Task ExercisePlayers(TelegramProfile fixture)
    {
        var voiceDir = Directory.CreateDirectory(Path.Combine(fixture.Files, "voice"));
        string silence = Path.Combine(voiceDir.FullName, "silence.oga");
        SilentOpus.Write(silence);
        var folder = Directory.CreateDirectory(Path.Combine(fixture.Files, "videos"));
        var videos = await StorageFolder.GetFolderFromPathAsync(folder.FullName);
        var clip = await videos.CreateFileAsync("color.mp4");
        var composition = new MediaComposition();
        composition.Clips.Add(MediaClip.CreateFromColor(Microsoft.UI.Colors.Blue, TimeSpan.FromSeconds(3)));
        var result = await composition.RenderToFileAsync(clip, MediaTrimmingPreference.Precise,
            MediaEncodingProfile.CreateMp4(VideoEncodingQuality.Qvga));
        Check(result == TranscodeFailureReason.None);

        Action<string> complete = null;
        using var host = new ChatPhotos((_, _) => { }, fixture, (_, _, _) => { },
            (_, _, _, done) => complete = done);
        var chat = new ChatRow(1, "Fixture", 0, null, 0, true, true, 0);
        var note = new PlaybackInfo(PlaybackKind.Voice, 11, 2, 0, 0, Waveform: VoiceWaveform.Read("AAA="));
        Check(note.Waveform is { Maximum: 0 });
        var video = new PlaybackInfo(PlaybackKind.Video, 12, 3, 320, 240);
        host.SelectWallpaper(chat);
        Check(!host.IsPlaybackFile(silence, false) && !host.IsPlaybackFile(silence, true));
        Check(host.IsPlaybackFile(clip.Path, false) && !host.IsPlaybackFile(clip.Path, true));
        host.TogglePlayback(1, 10, note);
        host.SelectWallpaper(chat with { Id = 2 });
        complete(silence);
        var drained = new TaskCompletionSource();
        Check(host.queue.TryEnqueue(() => drained.SetResult()));
        await drained.Task;
        Check(host.voice == null && host.playbackSource == null);

        host.SelectWallpaper(chat);
        async Task StartVoice()
        {
            host.TogglePlayback(1, 10, note);
            complete(silence);
            await Until(() => host.voice?.State == MediaPlaybackState.Playing);
            Check(host.player == null);
        }
        await StartVoice();
        await Until(() => host.voice == null && host.playbackSource == null);
        await StartVoice();
        host.ReconcilePlayback(chat, [], true);
        Check(host.voice == null && host.playbackSource == null);
        await StartVoice();
        host.TogglePlayback(1, 20, video);
        Check(host.voice == null);
        complete(clip.Path);
        await Until(() => host.playbackPath == clip.Path);
        nint surface = host.MakePlayer(7);
        Check(surface != 0);
        Marshal.Release(surface);
        host.Playable(null, 7, true);
        async Task VideoState(MediaPlaybackState state) =>
            await Until(() => host.player?.Player.PlaybackSession.PlaybackState == state);
        await VideoState(MediaPlaybackState.Playing);
        host.TogglePlayback(1, 20, video);
        await VideoState(MediaPlaybackState.Paused);
        host.TogglePlayback(1, 20, video);
        await VideoState(MediaPlaybackState.Playing);
        await StartVoice();
        host.SelectWallpaper(chat with { Id = 2 });
        Check(host.voice == null && host.playbackSource == null);
        host.SelectWallpaper(chat);
        await StartVoice();
        host.Dispose();
        Check(host.voice == null && host.player == null && host.playbackSource == null);
    }
}
#endif
