using System.Buffers.Binary;
using Loomgram;
using Windows.Media.Playback;

static void Check(bool success, string step)
{
    if (!success) throw new InvalidOperationException(step);
}

// One Ogg logical stream: OpusHead, OpusTags and 100 silent 20 ms frames.
static void Silence(string path)
{
    using var file = File.Create(path);
    int sequence = 0;
    void Page(byte flags, long samples, byte[] packet)
    {
        byte[] page = new byte[28 + packet.Length];
        "OggS"u8.CopyTo(page);
        page[5] = flags;
        BinaryPrimitives.WriteInt64LittleEndian(page.AsSpan(6), samples);
        BinaryPrimitives.WriteInt32LittleEndian(page.AsSpan(14), 1);
        BinaryPrimitives.WriteInt32LittleEndian(page.AsSpan(18), sequence++);
        page[26] = 1;
        page[27] = checked((byte)packet.Length);
        packet.CopyTo(page, 28);
        uint crc = 0;
        foreach (byte value in page)
        {
            crc ^= (uint)value << 24;
            for (int bit = 0; bit < 8; bit++)
                crc = (crc << 1) ^ ((crc & 0x80000000) == 0 ? 0u : 0x04c11db7u);
        }
        BinaryPrimitives.WriteUInt32LittleEndian(page.AsSpan(22), crc);
        file.Write(page);
    }
    Page(2, 0, [.."OpusHead"u8, 1, 1, 0, 0, 128, 187, 0, 0, 0, 0, 0]);
    Page(0, 0, [.."OpusTags"u8, 0, 0, 0, 0, 0, 0, 0, 0]);
    for (int n = 1; n <= 100; n++) Page((byte)(n == 100 ? 4 : 0), n * 960, [0xf8, 0xff, 0xfe]);
}

string root = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N"));
string folder = Directory.CreateDirectory(Path.Combine(root, "voice")).FullName;
try
{
    string good = Path.Combine(folder, "silence.oga");
    string bad = Path.Combine(folder, "bad.oga");
    Silence(good);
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
