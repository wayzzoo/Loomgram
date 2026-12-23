using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Loomgram.Telegram;

[Flags]
internal enum TextStyle { Bold = 1, Italic = 2, Underline = 4, Strike = 8, Mono = 16, Spoiler = 32 }

internal sealed record TextRun(string Body, TextStyle Style)
{
    public override string ToString() => nameof(TextRun);
}

internal sealed record MessageText(string Body, TextRun[] Runs = null)
{
    public override string ToString() => nameof(MessageText);

    public static MessageText Read(JsonNode formatted)
    {
        string text = (string)formatted?["text"] ?? "";
        if (formatted?["entities"] is not JsonArray { Count: > 0 } entities) return new(text);
        const string mask = "•••";
        var changes = new SortedDictionary<int, List<(TextStyle Style, int Delta)>>();
        void Change(int index, TextStyle style, int delta)
        {
            if (!changes.TryGetValue(index, out var list)) changes[index] = list = [];
            list.Add((style, delta));
        }
        bool Boundary(int i) => i == 0 || i == text.Length || !char.IsSurrogatePair(text, i - 1);
        foreach (var entity in entities)
        {
            var style = (string)entity?["type"]?["@type"] switch
            {
                "textEntityTypeBold" => TextStyle.Bold,
                "textEntityTypeItalic" => TextStyle.Italic,
                "textEntityTypeUnderline" => TextStyle.Underline,
                "textEntityTypeStrikethrough" => TextStyle.Strike,
                "textEntityTypeCode" or "textEntityTypePre" or "textEntityTypePreCode" => TextStyle.Mono,
                "textEntityTypeSpoiler" => TextStyle.Spoiler,
                _ => (TextStyle)0
            };
            if (style == 0) continue;
            int start = (int?)entity["offset"] ?? -1, length = (int?)entity["length"] ?? 0;
            if (start < 0 || length <= 0 || length > text.Length - start ||
                !Boundary(start) || !Boundary(start + length))
            {
                if (style == TextStyle.Spoiler) return new(mask);
                continue;
            }
            Change(start, style, 1);
            Change(start + length, style, -1);
        }
        if (changes.Count == 0) return new(text);
        var counts = new Dictionary<TextStyle, int>();
        var runs = new List<TextRun>();
        TextStyle active = 0;
        int cursor = 0;
        foreach (var (index, events) in changes)
        {
            var before = active;
            foreach (var (style, delta) in events)
            {
                counts[style] = counts.GetValueOrDefault(style) + delta;
                if (counts[style] > 0) active |= style;
                else active &= ~style;
            }
            bool hidden = before.HasFlag(TextStyle.Spoiler);
            if (before == active || (hidden && active.HasFlag(TextStyle.Spoiler))) continue;
            if (index > cursor) runs.Add(hidden ? new(mask, 0) : new(text[cursor..index], before));
            cursor = index;
        }
        if (cursor < text.Length) runs.Add(new(text[cursor..], 0));
        return new(string.Concat(runs.Select(r => r.Body)), runs.ToArray());
    }
}
