using System.Collections.Generic;
using Loom;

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