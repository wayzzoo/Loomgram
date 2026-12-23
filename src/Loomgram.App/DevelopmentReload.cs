#if DEBUG && LOOMGRAM_RELOAD
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.UI.Xaml;

namespace Loom;

public abstract partial class LoomView
{
    [DllImport("loom_presenter")]
    private static extern void loom_page_free(nint page);

    internal void ReplaceDocument(string path)
    {
        if (_view == 0) return;
        var next = LoomPage.Load(path);
        try
        {
            if (LoomNative.loom_view_reload(_view, next.Handle) != LoomStatus.Ok)
                throw new InvalidDataException("Incompatible Loom page.");
            Update();
            LoomNative.loom_presenter_refresh(_presenter.Handle);
        }
        finally { loom_page_free(next.Handle); }
    }
}

internal static class DevelopmentReload
{
    internal static void Attach(Window window, LoomView view, string name)
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", ".."));
        if (!File.Exists(Path.Combine(root, "src", "Loomgram.App", "Loomgram.csproj"))) return;
        var sources = Path.Combine(root, "ui", "screens");
        var compiler = Path.Combine(root, "external", "loom-rs", "target", "debug", "loom-compile.exe");
        var output = Path.Combine(root, "artifacts", $"{name}-{Environment.ProcessId}.loomp");
        var queue = window.DispatcherQueue;
        var timer = queue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(200);
        timer.IsRepeating = false;
        var watcher = new FileSystemWatcher(sources, "*.loom") { IncludeSubdirectories = true };
        bool closed = false, busy = false;
        int revision = 0;
        var reload = new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Key = Windows.System.VirtualKey.F5 };
        reload.Invoked += (_, args) =>
        {
            args.Handled = true;
            Interlocked.Increment(ref revision);
            if (!closed && !busy) timer.Start();
        };
        window.Content.KeyboardAcceleratorPlacementMode = Microsoft.UI.Xaml.Input.KeyboardAcceleratorPlacementMode.Hidden;
        window.Content.KeyboardAccelerators.Add(reload);
        void Changed(object sender, FileSystemEventArgs args)
        {
            Interlocked.Increment(ref revision);
            queue.TryEnqueue(() => { if (!closed && !busy) timer.Start(); });
        }
        timer.Tick += async (_, _) =>
        {
            if (closed || busy) return;
            busy = true;
            int current = Volatile.Read(ref revision);
            try
            {
                var start = new ProcessStartInfo(compiler)
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true,
                    ArgumentList =
                    {
                        "--library", Path.Combine(sources, "history.json"),
                        "--library", Path.Combine(sources, "macMotion.json"),
                        "--library", Path.Combine(sources, "app.json"),
                        "-o", output, Path.Combine(sources, name + ".loom")
                    }
                };
                using var process = Process.Start(start);
                var errors = process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();
                var diagnostics = await errors;
                if (closed || current != Volatile.Read(ref revision)) return;
                if (process.ExitCode != 0)
                    view.Presenter?.Tell(string.IsNullOrWhiteSpace(diagnostics) ? "Loom compilation failed." : diagnostics);
                else
                {
                    view.ReplaceDocument(output);
                    view.Presenter?.Tell(null);
                }
            }
            catch (Exception)
            {
                if (!closed) view.Presenter?.Tell("Loom reload failed. Check the compiler and page.");
            }
            finally
            {
                busy = false;
                if (!closed && current != Volatile.Read(ref revision)) timer.Start();
            }
        };
        window.Closed += (_, _) =>
        {
            closed = true;
            timer.Stop();
            watcher.Dispose();
        };
        watcher.Changed += Changed;
        watcher.Created += Changed;
        watcher.Renamed += Changed;
        watcher.Deleted += Changed;
        watcher.EnableRaisingEvents = true;
        timer.Start();
    }
}
#endif
