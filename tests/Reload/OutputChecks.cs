using Loom;

internal static class OutputChecks
{
    internal static async Task Run(string directory, ReloadInputs inputs, string compiler, string page)
    {
        var normal = Path.Combine(directory, "chats.loomp");
        var unrelated = Path.Combine(directory, "chats-1.loomp");
        File.WriteAllText(normal, "normal");
        File.WriteAllText(unrelated, "unrelated");
        using var otherWindow = new ReloadOutput(directory, "chats");
        File.WriteAllText(otherWindow.FileName, "other");

        foreach (bool closeEarly in new[] { false, true })
        {
            using var output = new ReloadOutput(directory, "chats");
            var task = output.Start(inputs.Compiler(compiler, output.FileName, page));
            if (closeEarly)
            {
                if (task.IsCompleted) throw new InvalidOperationException("Missed in-flight compilation.");
                output.Dispose();
            }
            var result = await task;
            if (result.ExitCode != 0) throw new InvalidOperationException("Fixture failed to compile.");
            if (!closeEarly)
            {
                if (!File.Exists(output.FileName)) throw new InvalidOperationException("Missing page.");
                output.Dispose();
            }
            for (int i = 0; i < 100 && File.Exists(output.FileName); i++) await Task.Delay(20);
            if (File.Exists(output.FileName) || File.ReadAllText(normal) != "normal" ||
                File.ReadAllText(unrelated) != "unrelated" || File.ReadAllText(otherWindow.FileName) != "other")
                throw new InvalidOperationException("Reload output ownership failed.");
        }
        Console.WriteLine("Normal close, close during compilation and independent outputs passed.");
    }
}
