using System;
using System.Collections.Generic;
using Loom;
using Loomgram.Telegram;
using Windows.Foundation;

namespace Loomgram;

internal sealed class HistoryRowProvider
{
    private readonly Dictionary<(long Key, long Revision), LoomArgument> rows = new();


    private long revision;



    private readonly Dictionary<long, PendingRow> pending = new();

    private readonly record struct PendingRow(
        MessageRow Message,
        string Day,
        long DayWidth,
        long DayHeight
    );

    internal LoomArgument Publish(MessageRow[] messages, DateTime today)
    {
        Clear();
        revision = checked(revision + 1);

        return ChatBindings.History(messages, today, (message, day, width, height) =>
        {
            long key = message.Id;

            pending.Add(key, new PendingRow(message, day, width, height));

            return LoomArgument.Record(
                ("k", key),
                ("r", revision),
                ("id", key),
                ("mine", message.Mine),
                ("sender", message.Sender),
                ("author", message.Author),
                ("reply", message.Reply),
                ("seconds", message.Time.ToUnixTimeSeconds()),
                ("day", day),
                ("dayWidth", width),
                ("dayHeight", height),
                ("unreadLabel", message.UnreadStart
                    ? ChatBindings.UnreadLabel()
                    : LoomArgument.None)
            );
        });
    }

    internal readonly record struct StatusIcon(
        string Image,
        Rect Frame
    );

    internal void Clear()
    {
        rows.Clear();
        pending.Clear();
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

        if (revision <= 0)
            return LoomArgument.None;

        if (rows.TryGetValue((key, revision), out var value))
            return value;

        if (revision != this.revision)
            return LoomArgument.None;

        if (!pending.TryGetValue(key, out var row))
            return LoomArgument.None;

        value = ChatBindings.Message(
            row.Message,
            row.Day,
            row.DayWidth,
            row.DayHeight
        );

        rows[(key, revision)] = value;
        pending.Remove(key);

        return value;
    }
}