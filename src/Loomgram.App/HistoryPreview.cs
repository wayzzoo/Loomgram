#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using Loom;
using Loomgram.Telegram;
using SkiaSharp;

namespace Loomgram;

internal sealed class HistoryPreview : ILoomContents, ILoomImages, IDisposable
{
    private readonly Dictionary<string, SKBitmap> images = new();
    private readonly ChatSnapshot snapshot;

    private HistoryPreview()
    {
        ChatRow[] chats = [Chat(101, "Тестовая переписка", 80), Chat(102, "Короткий диалог", 6)];
        snapshot = new ChatSnapshot([new FolderRow(0, "Все чаты", 0)], 0, chats, 0,
            [], [], 0, "", [], new CallPage([], true, false, false), null, 0);
    }

    internal static MainWindow Open(bool check = false)
    {
        var fixture = new HistoryPreview();
        var window = new MainWindow(preview: fixture);
        window.Display(fixture.snapshot);
        window.PreviewHistory(fixture.Select(101));
        if (check) window.CheckHistory();
        return window;
    }

    private static ChatRow Chat(long id, string name, int count) =>
        new(id, name, 0, Message(id, count), 0, false, false, count - 2, Status: "Демо");

    private static MessageRow Message(long chat, int id)
    {
        bool mine = id % 2 == 0;
        string text = (chat, id) switch
        {
            (102, _) => $"Второй диалог · {id}",
            (_, 77) => "Проверим, как ведёт себя длинное сообщение при изменении ширины окна. " +
                "Время и галочки должны оставаться справа, а текст — переноситься на следующую строку.",
            (_, 78) => "Вижу две галочки.",
            (_, 79) => "А после редактирования?",
            (_, 80) => "Всё на месте.",
            _ => $"Строка {id} · " + (mine ? "Исходящее сообщение" : "Входящее сообщение")
        };
        return new MessageRow(id, text, new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero).AddMinutes(id),
            mine, mine ? 1 : chat, null, false, "", 0, Edited: id % 10 == 9);
    }

    internal ChatSnapshot Select(long id)
    {
        var chat = Array.Find(snapshot.Chats, c => c.Id == id);
        if (chat == null) return snapshot;
        var messages = new MessageRow[checked((int)chat.Preview.Id)];
        for (int i = 0; i < messages.Length; i++) messages[i] = Message(id, i + 1);
        return snapshot with { Chat = id, History = messages };
    }

    public unsafe bool TryImage(ReadOnlySpan<byte> name, out LoomPixels pixels)
    {
        pixels = default;
        string key = name.SequenceEqual("chatReadMarkOutBubble1"u8) ? "check1" :
            name.SequenceEqual("chatReadMarkOutBubble2"u8) ? "check2" : null;
        if (key == null) return false;
        if (!images.TryGetValue(key, out var bitmap))
        {
            string data = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, key + ".path"));
            using var path = SKPath.ParseSvgPathData(data);
            path.FillType = SKPathFillType.EvenOdd;
            using var paint = new SKPaint { IsAntialias = true, Color = new SKColor(0x61, 0xb6, 0xf9) };
            bitmap = new SKBitmap(36, 36, SKColorType.Bgra8888, SKAlphaType.Premul);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);
            canvas.Scale(3);
            canvas.DrawPath(path, paint);
            images.Add(key, bitmap);
        }
        pixels = new LoomPixels { Pixels = (void*)bitmap.GetPixels(), Width = (uint)bitmap.Width,
            Height = (uint)bitmap.Height, Stride = (uint)bitmap.RowBytes };
        return true;
    }

    public unsafe nint Make(LoomView view, LoomItem* item) => 0;
    public unsafe bool Change(LoomView view, LoomItem* item) => false;
    public void Drop(LoomView view, ulong item) { }
    public void Playable(LoomView view, ulong item, bool playable) { }
    public unsafe bool Measure(LoomMeasure* what, out LoomPoint size) { size = default; return false; }

    public void Dispose()
    {
        foreach (var image in images.Values) image.Dispose();
        images.Clear();
    }
}
#endif
