namespace CoffeeBreak;

internal sealed record TrayMenuState(KeepAwakeMode Mode, int DurationMinutes, CountdownStatus? Countdown, bool AutostartEnabled);
