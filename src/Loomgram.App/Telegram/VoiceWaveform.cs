using System;
using System.Text.Json.Nodes;

namespace Loomgram.Telegram;

internal sealed class VoiceWaveform
{
    private const int MaxPackedBytes = 1024;
    private readonly byte[] samples;

    private VoiceWaveform(byte[] samples, byte maximum)
    {
        this.samples = samples;
        Maximum = maximum;
    }

    internal ReadOnlySpan<byte> Samples => samples;
    internal byte Maximum { get; }

    internal static VoiceWaveform Read(JsonNode node)
    {
        if (node is not JsonValue value || !value.TryGetValue<string>(out var text) ||
            string.IsNullOrEmpty(text) || text.Length > (MaxPackedBytes + 2) / 3 * 4) return null;

        Span<byte> packed = stackalloc byte[MaxPackedBytes];
        if (!Convert.TryFromBase64String(text, packed, out int length) || length == 0) return null;

        // Swift AudioWaveform reads five bits at a time, least significant bit first.
        var samples = new byte[length * 8 / 5];
        byte maximum = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            int offset = i * 5;
            int index = offset / 8;
            int shift = offset % 8;
            int bits = packed[index];
            if (shift > 3) bits |= packed[index + 1] << 8;
            samples[i] = (byte)((bits >> shift) & 31);
            maximum = Math.Max(maximum, samples[i]);
        }
        return new VoiceWaveform(samples, maximum);
    }
}
