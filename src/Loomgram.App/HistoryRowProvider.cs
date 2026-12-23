using System.Collections.Generic;
using Loom;

using Loomgram.Telegram;
using Windows.Foundation;

namespace Loomgram;

internal sealed class HistoryRowProvider
{
    private readonly Dictionary<(long Key, long Revision), LoomArgument> rows = new();

    internal void Clear()
    {
        rows.Clear();
    }

    internal void Set(long key, long revision, LoomArgument value)
    {
        rows[(key, revision)] = value;
    }

    internal static LoomArgument TextBubble(
        MessageRow message,
        Rect frame,
        Point textOrigin,
        Point timeOrigin)
    {
        return LoomArgument.Record(
            ("list", true),
            ("out", message.Mine),

            ("x", frame.X),
            ("y", frame.Y),
            ("w", frame.Width),
            ("h", frame.Height),

            ("text", ChatBindings.MessageSpans(message)),
            ("tx", textOrigin.X),
            ("ty", textOrigin.Y),

            ("time", ChatBindings.TimeSpans(message)),
            ("dx", timeOrigin.X),
            ("dy", timeOrigin.Y),

            ("tf", LoomArgument.None),
            ("chrome", LoomArgument.None),
            ("boxes", LoomArgument.List()),
            ("marks", LoomArgument.List()),
            ("parts", LoomArgument.List()),
            ("media", LoomArgument.List())
        );
    }

    internal LoomArgument RowData(LoomArguments args)
    {
        if (args.Count != 2)
            return LoomArgument.None;

        long key = args[0].ToInt64();
        long revision = args[1].ToInt64();

        if (revision == 0)
            return LoomArgument.None;

        return rows.TryGetValue((key, revision), out var value)
            ? value
            : LoomArgument.None;
    }
}