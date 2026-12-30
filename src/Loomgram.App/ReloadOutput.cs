#if DEBUG && LOOMGRAM_RELOAD
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Loom;

internal sealed class ReloadOutput(string directory, string name) : IDisposable
{
    internal string FileName { get; } = Path.Combine(directory,
        $"{name}-{Environment.ProcessId}-{Guid.NewGuid():N}.loomp");
    private Task running = Task.CompletedTask;
    private bool closed;

    internal Task<(int ExitCode, string Diagnostics)> Start(ProcessStartInfo start)
    {
        ObjectDisposedException.ThrowIf(closed, this);
        if (!running.IsCompleted) throw new InvalidOperationException("Reload already running.");
        var result = Compile(start);
        running = result;
        return result;
    }

    private static async Task<(int, string)> Compile(ProcessStartInfo start)
    {
        using var process = Process.Start(start);
        var errors = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(1));
        try { await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill();
            await process.WaitForExitAsync().ConfigureAwait(false);
            throw;
        }
        return (process.ExitCode, await errors.ConfigureAwait(false));
    }

    public void Dispose()
    {
        if (closed) return;
        closed = true;
        if (running.IsCompleted) Delete();
        else
        {
            // The final window can close before the dispatcher resumes the reload.
            new Thread(() =>
            {
                try { running.GetAwaiter().GetResult(); }
                catch (Exception) { /* Compilation failed while the window was closing. */ }
                Delete();
            }) { Name = "Loom reload cleanup", IsBackground = false }.Start();
        }
    }

    private void Delete()
    {
        try { File.Delete(FileName); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
#endif
