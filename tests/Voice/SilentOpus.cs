using System;
using System.Buffers.Binary;
using System.IO;

namespace Loomgram;

internal static class SilentOpus
{
    internal static void Write(string path)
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
}
