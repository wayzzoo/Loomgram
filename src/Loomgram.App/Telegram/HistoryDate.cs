using System;
using System.Globalization;

namespace Loomgram.Telegram;

// Local, unscheduled branch of chat.history.date-pill.loom for the Russian UI.
internal static class HistoryDate
{
    internal static string Title(DateTime date, DateTime today) =>
        date.Date == today.Date ? "Сегодня" :
        date.ToString(date.Year == today.Year ? "dd MMMM" : "dd MMMM yyyy",
            CultureInfo.GetCultureInfo("ru-RU"));
}
