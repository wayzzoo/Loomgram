using System;
using System.Collections.Generic;
using Loom;
using Loomgram.Telegram;
using Windows.Foundation;

namespace Loomgram;

internal sealed class HistoryRowProvider
{
    private readonly Dictionary<(long Key, long Revision), LoomArgument> rows = new();

#if DEBUG
    private long revision;
    private readonly Dictionary<long, MessageRow> pending = new();

    // The preview measures visible rows in Loom, so no estimated height is published.
    internal LoomArgument PublishPreview(long chat, MessageRow[] messages)
    {
        Clear();
        revision = checked(revision + 1);
        return ChatBindings.History(messages, DateTime.Today, (message, day, width, height) =>
        {
            long key = message.Id;
            pending.Add(key, message);
            return LoomArgument.Record(("k", key), ("r", revision), ("id", key),
                ("document", chat == 108), ("album", chat == 107),
                ("day", day), ("dayWidth", width), ("dayHeight", height),
                ("unreadLabel", message.UnreadStart ? ChatBindings.UnreadLabel() : LoomArgument.None));
        });
    }
#endif

    internal readonly record struct StatusIcon(
        string Image,
        Rect Frame
    );

    internal void Clear()
    {
        rows.Clear();
#if DEBUG
        pending.Clear();
#endif
    }

    internal LoomArgument Set(long key, long revision, double height, LoomArgument value)
    {
        if (!double.IsFinite(height) || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));

        if (revision <= 0)
            throw new ArgumentOutOfRangeException(nameof(revision));

        rows[(key, revision)] = value;

        return LoomArgument.Record(
            ("k", key),
            ("r", revision),
            ("h", height)
        );
    }

    internal static LoomArgument TextBubble(
        MessageRow message,
        Rect frame,
        Point textOrigin,
        Point timeOrigin,
        StatusIcon? state = null,
        StatusIcon? read = null,
        Point? editOrigin = null)
    {
        Rect stateFrame = state?.Frame ?? default;
        Rect readFrame = read?.Frame ?? default;
        bool showEdit = message.Edited && editOrigin.HasValue;
        Point edit = editOrigin ?? default;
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

            ("edit", showEdit
                ? ChatBindings.EditSpans()
                : LoomArgument.None),
            ("ex", edit.X),
            ("ey", edit.Y),


            ("state", state?.Image),
            ("sx", stateFrame.X),
            ("sy", stateFrame.Y),
            ("sw", stateFrame.Width),
            ("sh", stateFrame.Height),

            ("read", read?.Image),
            ("rx", readFrame.X),
            ("ry", readFrame.Y),
            ("rw", readFrame.Width),
            ("rh", readFrame.Height),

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

        if (rows.TryGetValue((key, revision), out var value)) return value;
#if DEBUG
        if (revision == this.revision && pending.Remove(key, out var message))
        {
            value = LoomArgument.Record(
                ("list", true), ("out", message.Mine), ("reply", message.Reply),
                ("author", message.Author), ("sender", message.Sender),
                ("kind", message.Playback?.Kind switch
                {
                    PlaybackKind.Video => "video",
                    PlaybackKind.Round => "round",
                    PlaybackKind.Audio => "music",
                    _ => message.Media != null ? "photo" : "text"
                }),
                ("width", (long)(message.Playback?.Width ?? message.Media?.Width ?? 0)),
                ("height", (long)(message.Playback?.Height ?? message.Media?.Height ?? 0)),
                ("above", message.Media?.Above ?? false),
                ("text", ChatBindings.MessageSpans(message)),
                ("time", ChatBindings.TimeSpans(message)),
                ("edit", message.Edited ? ChatBindings.EditSpans() : LoomArgument.None),
                ("sending", message.Sending));
            rows[(key, revision)] = value;
            return value;
        }
#endif
        return LoomArgument.None;
    }
}
