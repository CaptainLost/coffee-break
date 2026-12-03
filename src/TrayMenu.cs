namespace CoffeeBreak;

internal static class TrayMenu
{
    public static IReadOnlyList<MenuEntry> Build(TrayMenuState state)
    {
        List<MenuEntry> entries =
        [
            ModeItem("Off - normal Windows behavior", KeepAwakeMode.Off, state.Mode),
            ModeItem("Keep computer awake (display may turn off)", KeepAwakeMode.KeepSystemAwake, state.Mode),
            ModeItem("Keep computer and display awake", KeepAwakeMode.KeepSystemAndDisplayAwake, state.Mode),
            new MenuSeparator(),
            DurationSubmenu(state.DurationMinutes),
        ];

        if (state.Remaining is { } remaining)
            entries.Add(new MenuCommand($"Remaining: {Countdown.FormatAsHoursMinutesSeconds(remaining)}", null, MenuMark.None, IsMarked: false, Enabled: false));

        entries.AddRange(
        [
            new MenuSeparator(),
            new MenuCommand("Start with Windows", new TrayAction.ToggleAutostart(), MenuMark.Check, state.AutostartEnabled, Enabled: true),
            new MenuSeparator(),
            new MenuCommand("Exit", new TrayAction.Exit(), MenuMark.None, IsMarked: false, Enabled: true),
        ]);

        return entries;
    }

    private static MenuCommand ModeItem(string text, KeepAwakeMode mode, KeepAwakeMode currentMode) =>
        new(text, new TrayAction.SwitchMode(mode), MenuMark.Radio, mode == currentMode, Enabled: true);

    private static MenuSubmenu DurationSubmenu(int selectedMinutes) =>
        new("Duration",
        [
            .. KeepAwakeDurations.Options.Select(option => new MenuCommand(
                option.Label,
                new TrayAction.ChangeDuration(option.Minutes),
                MenuMark.Radio,
                option.Minutes == selectedMinutes,
                Enabled: true)),
        ]);
}
