namespace CoffeeBreak.Tests;

public sealed class SettingsTests
{
    [Fact]
    public void Numeric_mode_value_falls_back_to_defaults_instead_of_crashing()
    {
        var settings = Settings.FromJsonOrDefault("""{ "ModeToRestoreOnStartup": 7 }""");

        Assert.Equal(KeepAwakeMode.Off, settings.ModeToRestoreOnStartup);
    }

    [Fact]
    public void Malformed_json_falls_back_to_defaults()
    {
        var settings = Settings.FromJsonOrDefault("not json at all");

        Assert.Equal(KeepAwakeMode.Off, settings.ModeToRestoreOnStartup);
        Assert.Equal(KeepAwakeMode.KeepSystemAndDisplayAwake, settings.LastActiveMode);
        Assert.Equal(KeepAwakeDurations.UnlimitedMinutes, settings.DurationMinutes);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(7)]
    [InlineData(1500)]
    public void Unsupported_duration_is_replaced_with_unlimited(int minutes)
    {
        var settings = Settings.FromJsonOrDefault($$"""{ "DurationMinutes": {{minutes}} }""");

        Assert.Equal(KeepAwakeDurations.UnlimitedMinutes, settings.DurationMinutes);
        Assert.Null(settings.CountdownDuration);
    }

    [Fact]
    public void Off_as_last_active_mode_is_replaced_so_double_click_can_turn_something_on()
    {
        var settings = Settings.FromJsonOrDefault("""{ "LastActiveMode": "Off" }""");

        Assert.Equal(KeepAwakeMode.KeepSystemAndDisplayAwake, settings.LastActiveMode);
    }

    [Fact]
    public void Valid_settings_survive_a_json_round_trip()
    {
        var endsAt = new DateTime(2026, 12, 3, 14, 30, 0, DateTimeKind.Utc);
        var original = new Settings
        {
            ModeToRestoreOnStartup = KeepAwakeMode.KeepSystemAwake,
            LastActiveMode = KeepAwakeMode.KeepSystemAwake,
            DurationMinutes = 60,
            CountdownEndsAtUtc = endsAt,
        };

        var restored = Settings.FromJsonOrDefault(original.ToJson());

        Assert.Equal(KeepAwakeMode.KeepSystemAwake, restored.ModeToRestoreOnStartup);
        Assert.Equal(KeepAwakeMode.KeepSystemAwake, restored.LastActiveMode);
        Assert.Equal(TimeSpan.FromHours(1), restored.CountdownDuration);
        Assert.Equal(endsAt, restored.CountdownEndsAtUtc);
    }

    [Fact]
    public void Modes_are_written_as_names_not_numbers()
    {
        var json = new Settings { ModeToRestoreOnStartup = KeepAwakeMode.KeepSystemAwake }.ToJson();

        Assert.Contains("\"KeepSystemAwake\"", json);
    }
}
