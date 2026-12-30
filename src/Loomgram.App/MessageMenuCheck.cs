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

internal sealed class MessageMenuCheck(bool presentation) : LoomView
{
    private const int Cases = 29;
    protected override LoomPage Page { get; } = LoomPage.Load(
        presentation ? "message-presentation-check.loomp" : "message-menu-check.loomp");
    private int firstFailure;
    private int passed;
    private int received;
    private bool dates;
    private bool titles;

    internal static Window Run(bool presentation = false)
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
            "Peer.SavedMessages" => "Saved Messages",
            "Message.Context.RemoveGif" => "Remove GIF",
            "Context.ViewStickerSet" => "View Sticker Set",
            "Chat.Context.SaveRingtone.Add" => "Save for Notifications",
            "Chat.Context.SaveRingtone.AddSuccess" => "Tone saved to your sound library",
            "Chat.Context.SaveRingtone.RemoveSuccess" => "Tone successfully removed",
            "Chat.Context.CopyMedia" => "Copy Media",
            "Chat.Context.SaveMedia" => "Save As...",
            "Chat.Context.FavoriteGifs.Limit.Title" => "The Limit of Saved GIFs Reached",
            "Chat.Context.Sticker.AddedToFavorites" => "Sticker Added to Favorites",
            "Chat.Context.Sticker.RemovedFromFavorites" => "Sticker Removed from Favorites",
            "Gallery.Context.Original" => "Original",
            "Gallery.Context.SaveVideo" => "Save Video",
            "Chat.Context.BlockUser.Header" => "Block User",
            "Chat.Context.BlockGroup.Header" => "Block Group",
            "Chat.Context.BlockUser.Third" or "Chat.Context.BlockGroup.Third" => "Report Spam",
            "Chat.Context.BlockUser.OK" or "Chat.Context.BlockGroup.OK" => "Block",
            "Chat.Context.BlockUser.Cancel" or "Chat.Context.BlockGroup.Cancel" => "Cancel",
            "Chat.Quiz.Stop.Confirm.Header" => "Stop Quiz?",
            "Chat.Poll.Stop.Confirm.Header" => "Stop Poll?",
            "Chat.Quiz.Stop.Confirm.Text" => "If you stop this quiz now, nobody will be able to answer in it anymore. This action cannot be undone.",
            "Chat.Poll.Stop.Confirm.Text" => "If you stop this poll now, nobody will be able to vote in it anymore. This action cannot be undone.",
            "Alert.Confirm.Stop" => "Stop",
            "Gallery.Context.Alert.Downloaded" => "Downloaded. [Show in Finder](finder)",
            "Gallery.Context.Alert.Downloading" => "Downloading. [Show in Downloads](manager)",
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
        var view = new MessageMenuCheck(presentation) { Libraries = new LoomLibraries() };
        view.Libraries.Implement("menuDates.shortTime", args => ShortTime(args));
        view.Libraries.Implement("menuDates.formatDate", FormatDate);
        view.Libraries.Implement("menuDates.title", Title);
        presenter.Open(view);
        window.DispatcherQueue.TryEnqueue(() =>
        {
            Environment.ExitCode = presentation ? view.CheckPresentation() : view.CheckMenu();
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
            "Chat.Confirm.PinFor" => $"Pin for {first}",
            "Chat.Context.FavoriteGifs.Limit.Info" => $"{first} GIFs",
            "Chat.Context.BlockUser.Info" or "Chat.Context.BlockGroup.Info" => $"Do you want to block messages from {first}?",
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

    private unsafe int CheckMenu()
    {
        Send("fixture"u8, null, 0);
        DrainMenuChecks();
        return (((1 << Cases) - 1) ^ passed) | (dates && titles ? 0 : 1 << Cases) |
            (received == Cases ? 0 : 1 << (Cases + 1));
    }

    private unsafe int CheckPresentation()
    {
        for (long i = 0; i < 40; i++)
        {
            var sample = LoomValue.From(i);
            Send("format"u8, &sample, 1);
            DrainMenuChecks();
        }
        return received == 83 ? firstFailure : 84;
    }

    protected override unsafe void OnEvent(in LoomEvent e)
    {
        if (e.Kind != LoomEventKind.Named || e.ArgumentCount != 2) return;
        if (e.Name.Is("result"u8))
        {
            if (firstFailure == 0 && (e.Arguments[0].ToInt64() != received || !e.Arguments[1].ToBoolean()))
                firstFailure = received + 1;
            received++;
        }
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
