namespace CoffeeBreak.Tests;

public sealed class SessionRestoreTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Off_stays_off()
    {
        var plan = SessionRestore.Plan(new Settings { ModeToRestoreOnStartup = KeepAwakeMode.Off }, Now);

        Assert.Equal(new RestorePlan(KeepAwakeMode.Off, null), plan);
    }

    [Fact]
    public void Unlimited_mode_is_restored_without_countdown()
    {
        var settings = new Settings
        {
            ModeToRestoreOnStartup = KeepAwakeMode.KeepSystemAwake,
            DurationMinutes = KeepAwakeDurations.UnlimitedMinutes,
        };

        Assert.Equal(new RestorePlan(KeepAwakeMode.KeepSystemAwake, null), SessionRestore.Plan(settings, Now));
    }

    [Fact]
    public void Running_countdown_continues_with_the_time_that_was_left()
    {
        var settings = new Settings
        {
            ModeToRestoreOnStartup = KeepAwakeMode.KeepSystemAndDisplayAwake,
            DurationMinutes = 60,
            CountdownEndsAtUtc = Now.AddMinutes(10),
        };

        Assert.Equal(
            new RestorePlan(KeepAwakeMode.KeepSystemAndDisplayAwake, TimeSpan.FromMinutes(10)),
            SessionRestore.Plan(settings, Now));
    }

    [Fact]
    public void Countdown_that_ended_while_the_app_was_closed_restores_off()
    {
        var settings = new Settings
        {
            ModeToRestoreOnStartup = KeepAwakeMode.KeepSystemAwake,
            DurationMinutes = 30,
            CountdownEndsAtUtc = Now.AddMinutes(-1),
        };

        Assert.Equal(new RestorePlan(KeepAwakeMode.Off, null), SessionRestore.Plan(settings, Now));
    }

    [Fact]
    public void Remaining_time_is_capped_at_the_configured_duration()
    {
        var settings = new Settings
        {
            ModeToRestoreOnStartup = KeepAwakeMode.KeepSystemAwake,
            DurationMinutes = 15,
            CountdownEndsAtUtc = Now.AddDays(3),
        };

        Assert.Equal(
            new RestorePlan(KeepAwakeMode.KeepSystemAwake, TimeSpan.FromMinutes(15)),
            SessionRestore.Plan(settings, Now));
    }

    [Fact]
    public void Limited_duration_without_saved_deadline_starts_a_full_countdown()
    {
        var settings = new Settings
        {
            ModeToRestoreOnStartup = KeepAwakeMode.KeepSystemAwake,
            DurationMinutes = 120,
            CountdownEndsAtUtc = null,
        };

        Assert.Equal(
            new RestorePlan(KeepAwakeMode.KeepSystemAwake, TimeSpan.FromHours(2)),
            SessionRestore.Plan(settings, Now));
    }
}
