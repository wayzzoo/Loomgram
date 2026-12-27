using System;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using Loom;
using Loomgram.Telegram;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;


namespace Loomgram;

internal static class ChatBindings
{
    private static readonly string[] Colors = ["#8b77d8", "#dc8656", "#4097c9", "#4cad90", "#d5638e"];

    private static string FormatChatDate(DateTimeOffset time)
    {
        var days = (DateTime.Today - time.Date).Days;
        var ru = CultureInfo.GetCultureInfo("ru-RU");

        return days switch
        {
            <= 0 => time.ToString("HH:mm", CultureInfo.InvariantCulture),
            < 7 => time.ToString("ddd", ru).ToLowerInvariant(),
            _ => time.ToString("dd/MM", CultureInfo.InvariantCulture)
        };
    }

    private static double MeasureText(string text, double size, bool semibold)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontFamily = new FontFamily("ms-appx:///Fonts/OpenSans.ttc#Open Sans"),
            FontWeight = semibold
                ? Microsoft.UI.Text.FontWeights.SemiBold
                : Microsoft.UI.Text.FontWeights.Normal,
            IsTextScaleFactorEnabled = false
        };

        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        return Math.Ceiling(label.DesiredSize.Width);
    }

    internal static (double Title, double Status) MeasureHeader(ChatRow chat)
    {
        double title = MeasureText(chat.Title, 14, true);
        double status = MeasureText(chat.Status, 13, false);

        return (title, status);
    }

    private static TextBlock CreateMessageLabel()
    {
        return new TextBlock
        {
            FontFamily = new FontFamily("ms-appx:///Fonts/Inter.ttf#Inter"),
            FontSize = 12,
            FontWeight = Microsoft.UI.Text.FontWeights.Normal,
            IsTextScaleFactorEnabled = false,
            TextWrapping = Microsoft.UI.Xaml.TextWrapping.Wrap
        };
    }

    private static (double Width, double Height) MeasureMessage(
        TextBlock label, string text, double maxWidth)
    {
        label.Text = text;

        label.Measure(new Size(maxWidth, double.PositiveInfinity));

        return (
            Math.Ceiling(label.DesiredSize.Width),
            Math.Ceiling(label.DesiredSize.Height)
        );
    }

    private static (double Width, bool Single) MeasureLastLine(TextBlock label, string body, double maxWidth)
    {
        label.Arrange(new Rect(
            0, 0, maxWidth, label.DesiredSize.Height));

        var start = label.ContentStart.GetCharacterRect(
            Microsoft.UI.Xaml.Documents.LogicalDirection.Forward);

        var end = label.ContentEnd.GetCharacterRect(
            Microsoft.UI.Xaml.Documents.LogicalDirection.Backward);

        bool single = Math.Abs(start.Y - end.Y) < 1;
        // A bidi caret can sit at the left edge of the final run.
        // Reserve the full line if its right edge cannot be inferred.
        double right = single || body.AsSpan().ContainsAnyInRange('\u0590', '\u08ff')
            ? label.DesiredSize.Width : end.Right;
        return (Math.Ceiling(right), single);
    }


    private static TextBlock CreateStampLabel()
    {
        return new TextBlock
        {
            FontFamily = new FontFamily("ms-appx:///Fonts/OpenSans.ttc#Open Sans"),
            FontSize = 11,
            FontWeight = Microsoft.UI.Text.FontWeights.Normal,
            IsTextScaleFactorEnabled = false,
            TextWrapping = Microsoft.UI.Xaml.TextWrapping.NoWrap
        };
    }

    internal static LoomArgument Folder(FolderRow folder)
    {
        double titleWidth = MeasureText(folder.Title, 13, false);

        string count = folder.Unread == 0 ? "" : folder.Unread.ToString(CultureInfo.InvariantCulture);
        return LoomArgument.Record(("id", folder.Id.ToString(CultureInfo.InvariantCulture)), ("listId", (long)folder.Id),
            ("title", folder.Title), ("hasArchive", folder.HasArchive),
            ("titleWidth", titleWidth + 1),
            ("titleHeight", 16L),
            ("badgeText", count), ("badgeWidth", count == "" ? 0L : Math.Max(20L, 8L * count.Length + 8)),
            ("badgeHeight", 20L));
    }

    private static string Initials(string title) => string.Concat(title.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Take(2).Select(word => StringInfo.GetNextTextElement(word)));

    internal static LoomArgument Contact(ContactRow peer) => LoomArgument.Record(
        ("id", peer.Id), ("name", peer.Name), ("initials", Initials(peer.Name)),
        ("tint", Colors[Math.Abs(peer.Id % Colors.Length)]), ("photo", (long)peer.Photo), ("status", peer.Status));

    internal static LoomArgument Account(UserRow user) => user == null ? default : LoomArgument.Record(
        ("name", user.Name), ("initials", Initials(user.Name)), ("username", user.Username),
        ("tint", Colors[Math.Abs(user.Id % Colors.Length)]), ("photo", (long)user.Photo));

    internal static LoomArgument Call(CallRow call)
    {
        string status = call.Group ? "Групповой звонок" : call.Failed ? "Пропущенный" :
            call.Outgoing ? "Исходящий" : "Входящий";
        if (!call.Group && !call.Failed && call.Seconds > 0)
            status += call.Seconds < 60 ? $" ({call.Seconds} с)" : $" ({call.Seconds / 60} мин)";
        return LoomArgument.Record(("id", $"{call.Chat}:{call.Id}"), ("name", call.Title),
            ("initials", Initials(call.Title)), ("tint", Colors[Math.Abs(call.Chat % Colors.Length)]),
            ("photo", (long)call.Photo), ("status", status), ("failed", call.Failed),
            ("date", FormatChatDate(call.Time)));
    }

    internal static LoomArgument Row(ChatRow row)
    {
        var last = row.Preview;

        var preview = LoomArgument.Record(
            ("at", last == null ? "" : FormatChatDate(last.Time)),
            ("text", row.Activity != "" ? row.Activity : last?.Text ?? ""),
            ("sender", row.Activity == "" ? last?.Author ?? "" : ""),
            ("delivery", last is { Mine: true, Sending: "" } ? last.Id <= row.Outbox ? "read" : "sent" : ""),
            ("file", "")
        );
        return LoomArgument.Record(("id", row.Id), ("name", row.Title), ("initials", Initials(row.Title)),
            ("outside", row.Outside), ("userId", row.UserId),
            ("group", row.Group),
            ("pinned", row.Pinned), ("muted", row.Muted), ("marked", row.Marked),
            ("cloudDraft", row.Activity == "" ? row.Draft : ""),
            ("composerDraft", row.ComposerDraft), ("draftDate", (long)row.DraftDate),
            ("tint", Colors[Math.Abs(row.Id % Colors.Length)]), ("status", row.Status),
            ("activeNow", row.Activity != "" || row.Status == "в сети"),
            ("online", row.Status == "в сети"),
            ("writable", row.SupportsText && row.Allowed), ("outbox", row.Outbox),
            ("canSendPhotos", row.Attachments.Photos),
            ("canSendVideos", row.Attachments.Videos),
            ("canSendDocuments", row.Attachments.Documents),
            ("canSendAudio", row.Attachments.Audio),
            ("canSendAttachments", row.Attachments.Any),
            ("slow", row.Slow), ("supportsComposer", row.SupportsText),
            ("photo", (long)row.Photo), ("unread", (long)row.Unread), ("messages", LoomArgument.List(preview)));
    }

    // Called synchronously by the lazy Loom list on the window thread.
    internal sealed class Measurements
    {
        private readonly record struct Key(string Body, double Width, string Time, bool Edited, string Sending);
        private readonly Dictionary<Key, LoomArgument> rows = new();
        private readonly Queue<Key> order = new();
        private TextBlock text;
        private TextBlock time;

        private TextBlock transcript;

        private TextBlock composer;
        private TextBlock headerText;

        internal void Clear()
        {
            rows.Clear();
            order.Clear();
            if (text != null) text.Text = "";
        }

        internal LoomArgument MeasureMenuTitle(LoomArguments args)
        {
            if (args.Count != 1)
                return default;

            string title = args[0].ToText() ?? "";

            if (string.IsNullOrEmpty(title))
                return 0L;

            try
            {
                return MeasureText(title, 14, false);
            }
            catch (Exception)
            {
                return default;
            }
        }

        internal LoomArgument MeasureComposer(LoomArguments args)
        {
            if (args.Count != 2)
                return default;

            string body = args[0].ToText() ?? "";
            double width = args[1].ToDouble();

            if (!double.IsFinite(width) || width <= 0)
                return default;

            if (body.Length == 0)
                body = "Ag";

            try
            {
                composer ??= new TextBlock
                {
                    FontFamily = new FontFamily("ms-appx:///Fonts/OpenSans.ttc#Open Sans"),
                    FontSize = 14,
                    FontWeight = Microsoft.UI.Text.FontWeights.Normal,
                    IsTextScaleFactorEnabled = false,
                    TextWrapping = Microsoft.UI.Xaml.TextWrapping.Wrap
                };

                if (body.EndsWith('\n'))
                    body += "\u200B";

                var size = MeasureMessage(composer, body, width);

                return size.Height;
            }
            catch (Exception)
            {
                return default;
            }
        }

        internal LoomArgument MeasureHeaderText(LoomArguments args)
        {
            if (args.Count != 5)
                return default;

            string value = args[0].ToText() ?? "";
            double size = args[1].ToDouble();
            string weight = args[2].ToText() ?? "regular";
            double width = args[3].ToDouble();
            long lines = args[4].ToInt64();

            if (!double.IsFinite(size) || size <= 0 ||
                !double.IsFinite(width) || width < 0 ||
                lines < 0 || lines > int.MaxValue)
                return default;

            try
            {
                headerText ??= new TextBlock
                {
                    FontFamily = new FontFamily(
                        "ms-appx:///Fonts/OpenSans.ttc#Open Sans"
                    ),
                    IsTextScaleFactorEnabled = false,
                    UseLayoutRounding = false
                };

                headerText.Text = value;
                headerText.FontSize = size;

                headerText.FontWeight = weight switch
                {
                    "medium" => Microsoft.UI.Text.FontWeights.Medium,
                    "semibold" => Microsoft.UI.Text.FontWeights.SemiBold,
                    "bold" => Microsoft.UI.Text.FontWeights.Bold,
                    _ => Microsoft.UI.Text.FontWeights.Normal
                };

                headerText.MaxLines = (int)lines;

                headerText.TextWrapping = width > 0 && lines != 1
                    ? Microsoft.UI.Xaml.TextWrapping.Wrap
                    : Microsoft.UI.Xaml.TextWrapping.NoWrap;

                headerText.Measure(new Size(
                    width > 0 ? width : double.PositiveInfinity,
                    double.PositiveInfinity
                ));

                return LoomArgument.List(
                    headerText.DesiredSize.Width,
                    headerText.DesiredSize.Height
                );
            }
            catch (Exception)
            {
                return default;
            }
        }

        internal LoomArgument MeasureTranscript(LoomArguments args)
        {
            if (args.Count != 1)
                return default;

            string title = args[0].ToText() ?? "";

            try
            {
                transcript ??= new TextBlock
                {
                    FontFamily = new FontFamily(
                        "ms-appx:///Fonts/OpenSans.ttc#Open Sans"
                    ),
                    FontSize = 13,
                    FontWeight = Microsoft.UI.Text.FontWeights.Medium,
                    IsTextScaleFactorEnabled = false,
                    TextWrapping = Microsoft.UI.Xaml.TextWrapping.NoWrap
                };

                transcript.Text = title;

                transcript.Measure(new Size(
                    double.PositiveInfinity,
                    double.PositiveInfinity));

                return transcript.DesiredSize.Width;
            }
            catch (Exception)
            {
                return default;
            }
        }

        internal LoomArgument Measure(LoomArguments args)
        {
            if (args.Count != 5) return default;
            var key = new Key(args[0].ToText() ?? "", args[1].ToDouble(), args[2].ToText() ?? "",
                args[3].ToBoolean(), args[4].ToText() ?? "");
            if (!double.IsFinite(key.Width) || key.Width <= 0) return default;
            if (rows.TryGetValue(key, out var cached)) return cached;
            try
            {
                time ??= CreateStampLabel();
                var stamp = MeasureMessage(time, key.Time, double.PositiveInfinity);
                double edit = key.Edited ? MeasureMessage(time, "изм.", double.PositiveInfinity).Width : 0;
                double failed = key.Sending == "messageSendingStateFailed"
                    ? MeasureMessage(time, "Не отправлено", double.PositiveInfinity).Width : 0;
                (double Width, double Height) size = default;
                (double Width, bool Single) last = default;
                if (key.Body.Length > 0)
                {
                    text ??= CreateMessageLabel();
                    size = MeasureMessage(text, key.Body, key.Width);
                    last = MeasureLastLine(text, key.Body, key.Width);
                }
                var result = LoomArgument.Record(
                    ("textWidth", size.Width), ("textHeight", size.Height),
                    ("lastWidth", last.Width), ("singleLine", last.Single),
                    ("timeWidth", stamp.Width), ("stampHeight", Math.Max(stamp.Height, 12)),
                    ("editWidth", edit), ("failedWidth", failed));
                if (order.Count >= 256) rows.Remove(order.Dequeue());
                order.Enqueue(key);
                rows.Add(key, result);
                return result;
            }
            catch (Exception)
            {
                // Keep WinUI measurement failures inside the managed callback.
                return default;
            }
        }
    }

    internal static LoomArgument History(MessageRow[] messages, DateTime today) =>
        History(messages, today, Message);

    internal static LoomArgument History(MessageRow[] messages, DateTime today,
        Func<MessageRow, string, long, long, LoomArgument> bind)
    {
        var result = new LoomArgument[messages.Length];
        TextBlock label = null;
        DateTime previous = DateTime.MinValue;
        for (int i = 0; i < messages.Length; i++)
        {
            var date = messages[i].Time.Date;
            string day = "";
            long width = 0;
            long height = 0;
            if (previous != date)
            {
                previous = date;
                day = HistoryDate.Title(date, today);
                label ??= new TextBlock
                {
                    FontSize = 12,
                    FontFamily = new FontFamily("ms-appx:///Fonts/OpenSans.ttc#Open Sans"),
                    IsTextScaleFactorEnabled = false,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
                label.Text = day;
                label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                width = (long)Math.Ceiling(label.DesiredSize.Width) + 2;
                height = (long)Math.Ceiling(label.DesiredSize.Height);
            }
            var message = messages[i];

            result[i] = bind(message, day, width, height);
        }
        return LoomArgument.List(result);
    }

    private static LoomArgument Span(TextRun run) => LoomArgument.Record(
        ("text", run.Body), ("weight", run.Style.HasFlag(TextStyle.Bold) ? "bold" : "regular"),
        ("italic", run.Style.HasFlag(TextStyle.Italic)), ("mono", run.Style.HasFlag(TextStyle.Mono)),
        ("underline", run.Style.HasFlag(TextStyle.Underline)), ("strike", run.Style.HasFlag(TextStyle.Strike)));

    internal static LoomArgument UnreadLabel()
    {
        const string title = "Непрочитанные сообщения";
        var label = new TextBlock
        {
            FontFamily = new FontFamily("ms-appx:///Fonts/OpenSans.ttc#Open Sans"),
            FontSize = 13,
            IsTextScaleFactorEnabled = false
        };
        var size = MeasureMessage(label, title, double.PositiveInfinity);
        return LoomArgument.Record(("text", title), ("w", size.Width), ("h", size.Height));
    }

    internal static LoomArgument MessageSpans(MessageRow message)
    {
        if (message.Runs is { Length: > 0 })
            return LoomArgument.List(
                Array.ConvertAll(message.Runs, Span)
            );

        return LoomArgument.List(
            LoomArgument.Record(
                ("text", message.Media?.Caption ?? message.Text)
            )
        );
    }

    internal static LoomArgument TimeSpans(MessageRow message)
    {
        string time = message.Time.ToString(
            "HH:mm",
            CultureInfo.InvariantCulture
        );

        return LoomArgument.List(
            LoomArgument.Record(
                ("text", time)
            )
        );
    }

    internal static LoomArgument EditSpans()
    {
        return LoomArgument.List(
            LoomArgument.Record(
                ("text", "изм."),
                ("size", 11.0)
            )
        );
    }

    private static LoomArgument MediaDuration(PlaybackInfo playback)
    {
        if (playback == null || playback.Duration <= 0 ||
            playback.Kind is not (PlaybackKind.Video or PlaybackKind.Round))
            return LoomArgument.None;

        int seconds = playback.Duration;
        int minutes = seconds / 60 % 60;
        int hours = seconds / 3600;

        string text = hours > 0
            ? $"{hours}:{minutes:00}:{seconds % 60:00}"
            : $"{minutes:00}:{seconds % 60:00}";

        var label = new TextBlock
        {
            Text = text,
            FontSize = 10,
            FontFamily = new FontFamily(
                "ms-appx:///Fonts/OpenSans.ttc#Open Sans"),
            IsTextScaleFactorEnabled = false
        };

        label.Measure(new Size(
            double.PositiveInfinity,
            double.PositiveInfinity));

        return LoomArgument.Record(
            ("text", text),
            ("w", Math.Ceiling(label.DesiredSize.Width)),
            ("h", Math.Ceiling(label.DesiredSize.Height))
        );
    }

    internal static LoomArgument Message(MessageRow message, string day, long width, long height) => LoomArgument.Record(
        ("unreadLabel", message.UnreadStart ? UnreadLabel() : default),
        ("seconds", message.Time.ToUnixTimeSeconds()),
        ("edited", message.Edited),
        ("kind", message.Playback?.Kind switch
        {
            PlaybackKind.Video => "video",
            PlaybackKind.Round => "round",
            PlaybackKind.Audio => "music",
            PlaybackKind.Voice => "voice",
            _ => message.Media != null ? "photo" : "text"
        }),
        ("width", (long)(message.Playback?.Width ?? message.Media?.Width ?? 0)),
        ("height", (long)(message.Playback?.Height ?? message.Media?.Height ?? 0)),
        ("duration", (long)(message.Playback?.Duration ?? 0)),
        ("durationLabel", MediaDuration(message.Playback)),
        ("thumbnail", (long)(message.Playback?.Thumbnail ?? 0)),
        ("spans", message.Runs == null ? default(LoomArgument) : LoomArgument.List(Array.ConvertAll(message.Runs, Span))),
        ("day", day), ("dayWidth", width), ("dayHeight", height),
        ("id", message.Id), ("text", message.Media?.Caption ?? message.Text), ("at", message.Time.ToString("HH:mm", CultureInfo.InvariantCulture)),
        ("preview", message.Text), ("reply", message.Reply), ("sending", message.Sending),
        ("uploadToken", message.Upload?.Token ?? 0L),
        ("uploadCaption", message.Upload?.Caption ?? ""),
        ("uploadWidth", (long)(message.Upload?.Width ?? 0)),
        ("uploadHeight", (long)(message.Upload?.Height ?? 0)),
        ("still", (long)(message.Media?.File ?? 0)), ("above", message.Media?.Above ?? false),
        ("mw", (long)(message.Media?.Width ?? 0)), ("mh", (long)(message.Media?.Height ?? 0)),
        ("mine", message.Mine),
        ("sender", message.Sender), 
        ("author", message.Author),
        ("authorPhoto", (long)message.AuthorPhoto),
        ("authorInitials", message.Author == "" ? "" : Initials(message.Author)),
        ("authorTint", Colors[Math.Abs(message.Sender % Colors.Length)]));
}
