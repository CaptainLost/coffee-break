namespace CoffeeBreak;

internal static class TrayTooltip
{
    public const string AppName = "Coffee Break";

    public static string Text(KeepAwakeMode mode, CountdownStatus? countdown)
    {
        var status = mode switch
        {
            KeepAwakeMode.KeepSystemAwake => "computer stays awake",
            KeepAwakeMode.KeepSystemAndDisplayAwake => "computer and display stay awake",
            _ => "off",
        };

        return countdown is null
            ? $"{AppName}: {status}"
            : $"{AppName}: {status}\n{countdown.RemainingText}\n{countdown.EndsAtText}";
    }
}
