namespace CoffeeBreak;

internal abstract record TrayAction
{
    internal sealed record SwitchMode(KeepAwakeMode Mode) : TrayAction;

    internal sealed record ChangeDuration(int Minutes) : TrayAction;

    internal sealed record ToggleAutostart : TrayAction;

    internal sealed record Exit : TrayAction;
}
