namespace CoffeeBreak;

internal readonly record struct RestorePlan(KeepAwakeMode Mode, TimeSpan? CountdownDuration);

internal static class SessionRestore
{
    public static RestorePlan Plan(Settings settings, DateTime utcNow)
    {
        var mode = settings.ModeToRestoreOnStartup;

        if (mode == KeepAwakeMode.Off || settings.CountdownDuration is not { } configuredDuration)
            return new RestorePlan(mode, null);

        if (settings.CountdownEndsAtUtc is not { } endsAtUtc)
            return new RestorePlan(mode, configuredDuration);

        var remaining = endsAtUtc - utcNow;
        if (remaining <= TimeSpan.Zero)
            return new RestorePlan(KeepAwakeMode.Off, null);

        return new RestorePlan(mode, remaining < configuredDuration ? remaining : configuredDuration);
    }
}
