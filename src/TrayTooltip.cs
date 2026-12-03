namespace CoffeeBreak;

internal static class TrayTooltip
{
    public const string AppName = "Coffee Break";

    public static string Text(KeepAwakeMode mode, TimeSpan? remaining)
    {
        var status = mode switch
        {
            KeepAwakeMode.KeepSystemAwake => "computer stays awake",
            KeepAwakeMode.KeepSystemAndDisplayAwake => "computer and display stay awake",
            _ => "off",
        };

        return remaining is { } timeLeft
            ? $"{AppName}: {status}\nRemaining: {Countdown.FormatAsHoursMinutesSeconds(timeLeft)}"
            : $"{AppName}: {status}";
    }
}
