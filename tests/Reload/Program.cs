using System.Diagnostics;
using Loom;

var sources = Path.GetFullPath("ui/screens");
var compiler = Path.GetFullPath("artifacts/loom-renderer/target/debug/loom-compile.exe");
var directory = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N")));
var inputs = new ReloadInputs(directory.FullName);
var output = Path.Combine(directory.FullName, "check.loomp");

async Task Compile(bool valid)
{
    var start = inputs.Compiler(compiler, output, Path.Combine(sources, "chats.loom"));
    using var process = Process.Start(start);
    var errors = process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    var diagnostics = await errors;
    if (valid ? process.ExitCode != 0 : process.ExitCode != 2 ||
        !diagnostics.Contains("a library manifest must be JSON"))
        throw new InvalidOperationException($"Unexpected compiler result: {process.ExitCode}, {diagnostics}");
}

try
{
    foreach (var file in inputs.Libraries) File.Copy(Path.Combine(sources, Path.GetFileName(file)), file);
    await Compile(true);
    var nested = directory.CreateSubdirectory("nested");
    int changes = 0;
    using var watcher = inputs.Watch(() => Interlocked.Increment(ref changes));
    async Task ExpectChange(Action edit)
    {
        int before = Volatile.Read(ref changes);
        edit();
        for (int i = 0; i < 100 && Volatile.Read(ref changes) == before; i++) await Task.Delay(20);
        if (Volatile.Read(ref changes) == before) throw new InvalidOperationException("Missed edit.");
        await Task.Delay(200);
    }
    File.WriteAllText(Path.Combine(nested.FullName, "history.json"), "{}");
    File.WriteAllText(Path.Combine(directory.FullName, "extra.json"), "{}");
    await Compile(true);
    await Task.Delay(300);
    if (Volatile.Read(ref changes) != 0) throw new InvalidOperationException("Unrelated change.");
    foreach (var file in inputs.Libraries)
    {
        await ExpectChange(() => File.WriteAllText(file, "{"));
        var original = File.ReadAllBytes(output);
        await Compile(false);
        if (!original.SequenceEqual(File.ReadAllBytes(output))) throw new InvalidOperationException("Lost page.");
        var temp = file + ".tmp";
        File.Copy(Path.Combine(sources, Path.GetFileName(file)), temp);
        await ExpectChange(() => File.Move(temp, file, true));
        await Compile(true);
    }
    string page = Path.Combine(nested.FullName, "check.loom");
    await ExpectChange(() => File.WriteAllText(page, ""));
    await ExpectChange(() => File.Move(page, page + ".bak"));
    Console.WriteLine("Manifest writes, atomic recovery, nested Loom edits and ignored outputs passed.");
    await OutputChecks.Run(directory.FullName, inputs, compiler, Path.Combine(sources, "chats.loom"));
}
finally
{
    directory.Delete(true);
}
