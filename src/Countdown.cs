using System.Globalization;

namespace CoffeeBreak;

internal sealed class Countdown(Func<long> readMonotonicMilliseconds)
{
    private long? _deadlineMilliseconds;

    public static Countdown UsingSystemUptime() => new(() => Environment.TickCount64);

    public bool IsRunning => _deadlineMilliseconds is not null;

    public TimeSpan? Remaining => _deadlineMilliseconds is { } deadline
        ? TimeSpan.FromMilliseconds(Math.Max(0, deadline - readMonotonicMilliseconds()))
        : null;

    public bool HasElapsed => Remaining == TimeSpan.Zero;

    public void Start(TimeSpan duration) =>
        _deadlineMilliseconds = readMonotonicMilliseconds() + (long)duration.TotalMilliseconds;

    public void Stop() => _deadlineMilliseconds = null;

    public static string FormatAsHoursMinutesSeconds(TimeSpan remaining) =>
        string.Create(CultureInfo.InvariantCulture, $"{(int)remaining.TotalHours}:{remaining.Minutes:00}:{remaining.Seconds:00}");
}
