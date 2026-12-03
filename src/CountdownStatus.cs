using System.Globalization;

namespace CoffeeBreak;

internal sealed record CountdownStatus(TimeSpan Remaining, DateTime EndsAtLocal, DateTime NowLocal)
{
    public string RemainingText => $"Remaining: {Countdown.FormatAsHoursMinutesSeconds(Remaining)}";

    public string EndsAtText
    {
        get
        {
            var time = EndsAtLocal.ToString("HH:mm", CultureInfo.InvariantCulture);
            return EndsAtLocal.Date > NowLocal.Date ? $"Ends tomorrow at {time}" : $"Ends at {time}";
        }
    }
}
