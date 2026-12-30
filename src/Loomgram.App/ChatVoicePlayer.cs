using System;
using System.IO;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace Loomgram;

internal sealed class ChatVoicePlayer : IDisposable
{
    private readonly MediaPlayer player = new() { CommandManager = { IsEnabled = false } };
    private IRandomAccessStream stream;
    private MediaSource source;
    private bool disposed;

    internal MediaPlaybackState State => player.PlaybackSession.PlaybackState;
    internal event Action<bool> Finished;

    internal bool Open(string files, string path)
    {
        if (disposed || source != null || string.IsNullOrWhiteSpace(path) ||
            !Path.IsPathFullyQualified(path)) return false;
        try
        {
            string full = Path.GetFullPath(path);
            string directory = Path.Combine(files, "voice");
            if (!string.Equals(Path.GetDirectoryName(full), directory, StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileName(full).Contains(':') ||
                ((File.GetAttributes(full) | File.GetAttributes(directory)) & FileAttributes.ReparsePoint) != 0)
                return false;

            var input = File.OpenRead(full);
            try
            {
                Span<byte> header = stackalloc byte[36];
                input.ReadExactly(header);
                if (!header[..4].SequenceEqual("OggS"u8) || header[4] != 0 || header[5] != 2 ||
                    header[26] != 1 || !header[28..].SequenceEqual("OpusHead"u8)) return false;
                input.Position = 0;
                stream = input.AsRandomAccessStream();
            }
            finally
            {
                if (stream == null) input.Dispose();
            }
            source = MediaSource.CreateFromStream(stream, "audio/ogg");
            player.MediaEnded += Ended;
            player.MediaFailed += Failed;
            player.Source = source;
            return true;
        }
        catch (Exception)
        {
            Dispose();
            return false;
        }
    }

    private void Ended(MediaPlayer sender, object args) => Finished?.Invoke(true);
    private void Failed(MediaPlayer sender, MediaPlayerFailedEventArgs args) => Finished?.Invoke(false);

    internal void Toggle()
    {
        if (disposed || source == null) return;
        if (State == MediaPlaybackState.Playing) player.Pause();
        else player.Play();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Finished = null;
        player.MediaEnded -= Ended;
        player.MediaFailed -= Failed;
        player.Dispose();
        source?.Dispose();
        stream?.Dispose();
    }
}
