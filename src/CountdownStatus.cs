using System.Globalization;

namespace CoffeeBreak;

internal sealed record CountdownStatus(TimeSpan Remaining, DateTime EndsAtLocal, DateTime NowLocal)
{
    public string Text => $"Remaining: {Countdown.FormatAsHoursMinutesSeconds(Remaining)} ({EndDescription})";

    private string EndDescription
    {
        get
        {
            var time = EndsAtLocal.ToString("HH:mm", CultureInfo.InvariantCulture);
            return EndsAtLocal.Date > NowLocal.Date ? $"ends tomorrow at {time}" : $"ends at {time}";
        }
    }
}
