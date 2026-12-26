using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI.ViewManagement;

namespace Loomgram;

internal sealed class MenuIconAnimation : IDisposable
{
    private readonly MenuIconFrames frames;
    private readonly WriteableBitmap output = new(MenuIconFrames.Pixels, MenuIconFrames.Pixels);
    private readonly DispatcherTimer timer = new();
    private readonly Stopwatch clock = new();
    private readonly UISettings settings = new();
    private bool hot;
    private bool playable = true;
    private uint tint;
    internal string Key { get; }
    internal Image Image { get; } = new() { IsHitTestVisible = false };

    internal MenuIconAnimation(string key)
    {
        Key = key;
        Image.Source = output;
        frames = new MenuIconFrames(key);
        timer.Interval = TimeSpan.FromSeconds(1 / frames.Fps);
        timer.Tick += Tick;
    }

    internal void Update(bool hovered, uint color)
    {
        tint = color;
        if (hot != hovered)
        {
            hot = hovered;
            clock.Reset();
        }
        Draw();
    }

    internal void SetPlayable(bool visible)
    {
        if (playable == visible) return;
        playable = visible;
        if (!visible)
        {
            timer.Stop();
            clock.Stop();
        }
        else Tick(null, null);
    }

    private void Tick(object sender, object args)
    {
        try { Draw(); }
        catch (Exception) { timer.Stop(); }
    }

    private void Draw()
    {
        bool animate = hot && playable && settings.AnimationsEnabled;
        double time = animate ? clock.Elapsed.TotalSeconds : 0;
        if (animate && time < frames.Duration)
        {
            clock.Start();
            if (!timer.IsEnabled) timer.Start();
        }
        else
        {
            timer.Stop();
            clock.Stop();
        }
        using (var stream = output.PixelBuffer.AsStream()) stream.Write(frames.Render(time, tint));
        output.Invalidate();
    }

    public void Dispose()
    {
        timer.Stop();
        timer.Tick -= Tick;
        Image.Source = null;
        frames.Dispose();
    }
}
