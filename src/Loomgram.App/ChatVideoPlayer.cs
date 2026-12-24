using System;

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace Loomgram;



internal sealed class ChatVideoPlayer : IDisposable
{
    internal readonly MediaPlayer Player = new()
    {
        CommandManager = { IsEnabled = false }
    };

    internal readonly MediaPlayerElement Surface = new()
    {
        AreTransportControlsEnabled = false,
        Stretch = Stretch.UniformToFill,
        IsHitTestVisible = false
    };

    internal readonly Grid Host = new()
    {
        IsHitTestVisible = false
    };


    private MediaSource source;
    private bool disposed;
    private bool visible;
    private bool paused = true;

    internal ChatVideoPlayer(bool round)
    {
        Host.Children.Add(Surface);

        if (round)
        {
            Host.SizeChanged += OnSizeChanged;
        }
        else
        {
            Host.CornerRadius = new CornerRadius(16);
        }
        Surface.SetMediaPlayer(Player);
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        Host.CornerRadius = new CornerRadius(
            Math.Min(e.NewSize.Width, e.NewSize.Height) / 2
        );
    }

    internal void SetSource(MediaSource media)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        ArgumentNullException.ThrowIfNull(media);

        if (ReferenceEquals(source, media))
            return;

        Player.Pause();
        Player.Source = null;

        source?.Dispose();
        source = media;

        Player.Source = source;
        UpdatePlayback();
    }

    internal void SetVisible(bool value)
    {
        if (disposed || visible == value)
            return;

        visible = value;
        UpdatePlayback();
    }

    internal void Play()
    {
        if (disposed)
            return;

        paused = false;
        UpdatePlayback();
    }

    internal void Pause()
    {
        if (disposed)
            return;

        paused = true;
        UpdatePlayback();
    }

    internal void Toggle()
    {
        if (paused)
            Play();
        else
            Pause();
    }

    private void UpdatePlayback()
    {
        if (disposed || source == null)
            return;

        if (visible && !paused)
            Player.Play();
        else
            Player.Pause();
    }

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;

        Host.SizeChanged -= OnSizeChanged;

        Player.Pause();
        Surface.SetMediaPlayer(null);
        Player.Source = null;

        source?.Dispose();
        source = null;

        Player.Dispose();
    }
}