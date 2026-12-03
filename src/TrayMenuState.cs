namespace CoffeeBreak;

internal sealed record TrayMenuState(KeepAwakeMode Mode, int DurationMinutes, TimeSpan? Remaining, bool AutostartEnabled);
