namespace CoffeeBreak.Tests;

public sealed class TrayMenuTests
{
    private static TrayMenuState State(
        KeepAwakeMode mode = KeepAwakeMode.Off,
        int durationMinutes = KeepAwakeDurations.UnlimitedMinutes,
        CountdownStatus? countdown = null,
        bool autostartEnabled = false) =>
        new(mode, durationMinutes, countdown, autostartEnabled);

    private static readonly CountdownStatus RunningCountdown =
        new(new TimeSpan(0, 42, 17), new DateTime(2026, 12, 3, 17, 35, 20), new DateTime(2026, 12, 3, 16, 53, 3));

    [Fact]
    public void Top_level_layout_matches_the_design()
    {
        var menu = TrayMenu.Build(State());

        Assert.Collection(menu,
            entry => Assert.IsType<MenuCommand>(entry),
            entry => Assert.IsType<MenuCommand>(entry),
            entry => Assert.IsType<MenuCommand>(entry),
            entry => Assert.IsType<MenuSeparator>(entry),
            entry => Assert.Equal("Duration", Assert.IsType<MenuSubmenu>(entry).Text),
            entry => Assert.IsType<MenuSeparator>(entry),
            entry => Assert.Equal("Start with Windows", Assert.IsType<MenuCommand>(entry).Text),
            entry => Assert.IsType<MenuSeparator>(entry),
            entry => Assert.Equal("Exit", Assert.IsType<MenuCommand>(entry).Text));
    }

    [Fact]
    public void Mode_items_mark_only_the_current_mode()
    {
        var menu = TrayMenu.Build(State(mode: KeepAwakeMode.KeepSystemAwake));

        var modeItems = menu.Take(3).Cast<MenuCommand>().ToList();

        Assert.Equal(
            new[] { "Off - normal Windows behavior", "Keep computer awake (display may turn off)", "Keep computer and display awake" },
            modeItems.Select(item => item.Text));
        Assert.All(modeItems, item => Assert.Equal(MenuMark.Radio, item.Mark));
        Assert.Equal(new[] { false, true, false }, modeItems.Select(item => item.IsMarked));
        Assert.Equal(
            new TrayAction?[]
            {
                new TrayAction.SwitchMode(KeepAwakeMode.Off),
                new TrayAction.SwitchMode(KeepAwakeMode.KeepSystemAwake),
                new TrayAction.SwitchMode(KeepAwakeMode.KeepSystemAndDisplayAwake),
            },
            modeItems.Select(item => item.Action));
    }

    [Fact]
    public void Duration_submenu_lists_every_option_and_marks_the_selected_one()
    {
        var submenu = Assert.Single(TrayMenu.Build(State(durationMinutes: 60)).OfType<MenuSubmenu>());

        var items = submenu.Entries.Cast<MenuCommand>().ToList();

        Assert.Equal(KeepAwakeDurations.Options.Select(option => option.Label), items.Select(item => item.Text));
        Assert.All(items, item => Assert.Equal(MenuMark.Radio, item.Mark));
        Assert.Equal(new[] { "1 hour" }, items.Where(item => item.IsMarked).Select(item => item.Text));
        Assert.Equal(
            KeepAwakeDurations.Options.Select(option => (TrayAction?)new TrayAction.ChangeDuration(option.Minutes)),
            items.Select(item => item.Action));
    }

    [Fact]
    public void Remaining_time_is_hidden_without_a_countdown()
    {
        var menu = TrayMenu.Build(State(mode: KeepAwakeMode.KeepSystemAwake));

        Assert.DoesNotContain(menu.OfType<MenuCommand>(), item => item.Text.StartsWith("Remaining:", StringComparison.Ordinal));
        Assert.DoesNotContain(menu.OfType<MenuCommand>(), item => item.Text.StartsWith("Ends", StringComparison.Ordinal));
    }

    [Fact]
    public void Remaining_time_is_shown_disabled_during_a_countdown()
    {
        var menu = TrayMenu.Build(State(mode: KeepAwakeMode.KeepSystemAwake, durationMinutes: 60, countdown: RunningCountdown));

        var entryAfterSubmenu = menu[menu.ToList().FindIndex(entry => entry is MenuSubmenu) + 1];

        var remaining = Assert.IsType<MenuCommand>(entryAfterSubmenu);
        Assert.Equal("Remaining: 0:42:17", remaining.Text);
        Assert.False(remaining.Enabled);
        Assert.Null(remaining.Action);
    }

    [Fact]
    public void End_time_follows_remaining_during_a_countdown()
    {
        var menu = TrayMenu.Build(State(mode: KeepAwakeMode.KeepSystemAwake, durationMinutes: 60, countdown: RunningCountdown));

        var entryAfterRemaining = menu[menu.ToList().FindIndex(entry => entry is MenuSubmenu) + 2];

        var endsAt = Assert.IsType<MenuCommand>(entryAfterRemaining);
        Assert.Equal("Ends at 17:35", endsAt.Text);
        Assert.False(endsAt.Enabled);
        Assert.Null(endsAt.Action);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Autostart_item_reflects_registry_state(bool enabled)
    {
        var menu = TrayMenu.Build(State(autostartEnabled: enabled));

        var autostart = Assert.Single(menu.OfType<MenuCommand>(), item => item.Text == "Start with Windows");

        Assert.Equal(MenuMark.Check, autostart.Mark);
        Assert.Equal(enabled, autostart.IsMarked);
        Assert.Equal<TrayAction?>(new TrayAction.ToggleAutostart(), autostart.Action);
    }

    [Fact]
    public void Menu_ends_with_exit()
    {
        var menu = TrayMenu.Build(State());

        var exit = Assert.IsType<MenuCommand>(menu[^1]);

        Assert.Equal("Exit", exit.Text);
        Assert.Equal<TrayAction?>(new TrayAction.Exit(), exit.Action);
        Assert.IsType<MenuSeparator>(menu[^2]);
    }
}
