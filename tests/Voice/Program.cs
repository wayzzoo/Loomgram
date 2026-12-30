using Loomgram;
using Windows.Media.Playback;

static void Check(bool success, string step)
{
    if (!success) throw new InvalidOperationException(step);
}

string root = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N"));
string folder = Directory.CreateDirectory(Path.Combine(root, "voice")).FullName;
try
{
    string good = Path.Combine(folder, "silence.oga");
    string bad = Path.Combine(folder, "bad.oga");
    SilentOpus.Write(good);
    File.WriteAllBytes(bad, new byte[64]);
    string other = Path.Combine(root, "other.oga");
    File.Copy(good, other);
    using var voice = new ChatVoicePlayer();
    Check(!voice.Open(root, other), "wrong directory");
    Check(!voice.Open(root, bad), "corrupt header");
    var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    voice.Finished += ok => done.TrySetResult(ok);
    Check(voice.Open(root, good), "open");
    async Task Toggle(MediaPlaybackState state)
    {
        voice.Toggle();
        for (int i = 0; i < 200 && voice.State != state && !done.Task.IsCompleted; i++)
            await Task.Delay(25);
        Check(voice.State == state, $"Expected {state}, got {voice.State}, completion: {done.Task.Status}");
    }
    await Toggle(MediaPlaybackState.Playing);
    await Toggle(MediaPlaybackState.Paused);
    await Toggle(MediaPlaybackState.Playing);
    Check(await done.Task.WaitAsync(TimeSpan.FromSeconds(8)), "end of stream");
    Console.WriteLine("Silent Ogg Opus: path, corruption, play, pause, resume and end passed.");
}
finally
{
    Directory.Delete(root, true);
}
