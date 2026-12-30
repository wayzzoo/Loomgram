#if DEBUG
using System;
using System.Globalization;
using Loom;
using Microsoft.UI.Xaml;

namespace Loom;

public abstract unsafe partial class LoomView
{
    [System.Runtime.InteropServices.DllImport("loom_presenter")]
    private static extern LoomEvent* loom_view_next_event(nint view);

    internal void DrainMenuChecks()
    {
        while (_view != 0)
        {
            var next = loom_view_next_event(_view);
            if (next == null) break;
            OnEvent(in *next);
        }
    }
}

internal sealed class MessageMenuCheck : LoomView
{
    private const int Cases = 29;
    protected override LoomPage Page { get; } = LoomPage.Load("message-menu-check.loomp");
    private int passed;
    private int received;
    private bool dates;
    private bool titles;

    internal static Window Run()
    {
        var presenter = new LoomPresenter();
        var window = new Window { Content = presenter.Element, Title = "Loomgram" };
        window.AppWindow.Move(new Windows.Graphics.PointInt32(-16000, -16000));
        window.AppWindow.Show(false);
        window.Closed += (_, _) => presenter.Dispose();
        TimeZone = TimeZoneInfo.Utc;
        Culture = CultureInfo.GetCultureInfo("ru-RU");
        Localize = (key, count) => key switch
        {
            "Chat.Context.Translate" => "Translate",
            "Chat.Context.CopyText" => "Copy Text",
            "MessageContext.CopyMessageLink1" => "Copy Message Link",
            "Chat.Context.ViewStatistics" => "View Statistics",
            "Message.Context.ViewReplies_other" => $"View {count} Replies",
            "Message.Context.Edit" => "Edit",
            "Message.Context.Pin" => "Pin",
            "Message.Context.Select" => "Select",
            "Message.Context.Delete" => "Delete",
            "Message.Context.Report" => "Report",
            "Chat.Context.Scheduled.SendNow" => "Send Now",
            "Chat.Context.Scheduled.Reschedule" => "Re-schedule",
            "Chat.CopySelectedText" => "Copy Selected Text",
            "Chat.Context.SaveSelectedPhotos" => "Save Selected Photos...",
            "Chat.Message.Sponsored.Advertiser" => "Advertiser info",
            "ChatMessage.Sponsored.About" => "About This Ad",
            "ChatMessage.Sponsored.Report" => "Report Ad",
            "Chat.Context.HideAd" => "Hide Ad",
            "ChatMenu.AddedByYou" => "You",
            "Chat.Context.Selection.Copy" => "Copy Selected as Text",
            "Chat.Context.Selection.SendNow" => "Send selected now",
            "Chat.Context.Selection.Delete" => "Delete Selected",
            "Chat.Context.Selection.Clear" => "Clear Selection",
            "Chat.Context.Selection.Forward" => "Forward Selected",
            "Chat.Context.Selection.Reschedule" => "Reschedule Selected",
            "Chat.Scheduled.ConfirmNow" => "Send message now?",
            "Chat.Scheduled.ConfirmManyNow" => $"Send {count} messages now?",
            "Modal.Send" => "Send",
            "UnknownError" => "An error occurred, please try again later.",
            "Message.Context.Reply1" => "Reply",
            "Message.Context.Forward" => "Forward",
            "Navigation.Done" => "Done",
            "Housekeeping.Actions.Reschedule" => "Reschedule",
            _ => key
        };
        var view = new MessageMenuCheck { Libraries = new LoomLibraries() };
        view.Libraries.Implement("menuDates.shortTime", args => ShortTime(args));
        view.Libraries.Implement("menuDates.formatDate", FormatDate);
        view.Libraries.Implement("menuDates.title", Title);
        presenter.Open(view);
        window.DispatcherQueue.TryEnqueue(() =>
        {
            view.Replay();
            view.DrainMenuChecks();
            Environment.ExitCode = (((1 << Cases) - 1) ^ view.passed) | (view.dates && view.titles ? 0 : 1 << Cases) |
                (view.received == Cases ? 0 : 1 << (Cases + 1));
            window.Close();
        });
        return window;
    }

    private static LoomArgument Title(LoomArguments args)
    {
        string key = args[0].ToText();
        string first = args[1].ToText();
        const string prefix = "Time.PreciseDate_m";
        if (key.StartsWith(prefix, StringComparison.Ordinal) &&
            int.TryParse(key.AsSpan(prefix.Length), out int month) && month is >= 1 and <= 12)
        {
            string name = CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month);
            return $"{name} {first}, {args[2].ToText()} at {args[3].ToText()}";
        }
        return key switch
        {
            "Time.TodayAt" => $"today at {first}",
            "ChatMessageMenu.SentAt" => $"Sent {first}",
            "ChatMenu.AddedBy" => $"Added by {first}\non {args[2].ToText()}",
            _ => LoomArgument.None
        };
    }

    private static CultureInfo Locale(LoomValue value)
    {
        if (value.Kind == LoomValueKind.None) return Culture;
        if (value.ToText() is not { Length: > 0 and <= 64 } name) return null;
        try { return CultureInfo.GetCultureInfo(name.Replace('_', '-')); }
        catch (CultureNotFoundException) { return null; }
    }

    private static string ShortTime(LoomArguments args)
    {
        if (args[0].Kind != LoomValueKind.Int || args[1].Kind != LoomValueKind.Int ||
            args[0].Integer is < 0 or > 23 || args[1].Integer is < 0 or > 59 ||
            Locale(args[2]) is not { } culture) return null;
        return new TimeOnly((int)args[0].Integer, (int)args[1].Integer).ToString("t", culture);
    }

    private static LoomArgument FormatDate(LoomArguments args)
    {
        if (args[0].Kind != LoomValueKind.Int || args[1].ToText() != "dateTimeSeconds" ||
            Locale(args[2]) is not { } culture) return LoomArgument.None;
        var zone = args[3].Kind == LoomValueKind.None ? TimeZone :
            args[3].ToText() == "UTC" ? TimeZoneInfo.Utc : null;
        if (zone == null) return LoomArgument.None;
        try
        {
            var date = DateTimeOffset.FromUnixTimeSeconds(args[0].Integer);
            return TimeZoneInfo.ConvertTime(date, zone).ToString("G", culture);
        }
        catch (ArgumentOutOfRangeException) { return LoomArgument.None; }
    }

    private unsafe void Replay() => Send("fixture"u8, null, 0);

    protected override unsafe void OnEvent(in LoomEvent e)
    {
        if (e.Kind != LoomEventKind.Named || e.ArgumentCount != 2) return;
        if (e.Name.Is("check"u8) && e.Arguments[0].ToInt64() is >= 0 and < Cases)
        {
            received++;
            if (e.Arguments[1].ToBoolean()) passed |= 1 << (int)e.Arguments[0].ToInt64();
        }
        if (e.Name.Is("dates"u8))
            dates = e.Arguments[0].ToText() == "13:02" && e.Arguments[1].ToText() == "01.01.1970 13:02:03";
        if (e.Name.Is("titles"u8)) titles = e.Arguments[0].ToBoolean() && e.Arguments[1].ToBoolean();
    }
}
#endif
