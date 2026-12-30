#if DEBUG && LOOMGRAM_RELOAD
using System;
using System.Diagnostics;
using System.IO;

namespace Loom;

internal sealed class ReloadInputs(string sources)
{
    internal readonly string[] Libraries =
    [
        Path.Combine(sources, "history.json"),
        Path.Combine(sources, "macMotion.json"),
        Path.Combine(sources, "app.json")
    ];

    private bool Includes(string path) =>
        path.EndsWith(".loom", StringComparison.OrdinalIgnoreCase) ||
        Array.Exists(Libraries, file => string.Equals(path, file, StringComparison.OrdinalIgnoreCase));

    internal ProcessStartInfo Compiler(string compiler, string output, string page)
    {
        var start = new ProcessStartInfo(compiler)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true
        };
        foreach (string library in Libraries)
        {
            start.ArgumentList.Add("--library");
            start.ArgumentList.Add(library);
        }
        start.ArgumentList.Add("-o");
        start.ArgumentList.Add(output);
        start.ArgumentList.Add(page);
        return start;
    }

    internal FileSystemWatcher Watch(Action changed)
    {
        var watcher = new FileSystemWatcher(sources) { IncludeSubdirectories = true };
        void Changed(object sender, FileSystemEventArgs args)
        {
            if (Includes(args.FullPath) || args is RenamedEventArgs rename && Includes(rename.OldFullPath))
                changed();
        }
        watcher.Changed += Changed;
        watcher.Created += Changed;
        watcher.Renamed += Changed;
        watcher.Deleted += Changed;
        watcher.EnableRaisingEvents = true;
        return watcher;
    }
}
#endif
