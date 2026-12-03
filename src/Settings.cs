using System.Text.Json;
using System.Text.Json.Serialization;

namespace CoffeeBreak;

internal sealed class Settings
{
    private const KeepAwakeMode DefaultActiveMode = KeepAwakeMode.KeepSystemAndDisplayAwake;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public KeepAwakeMode ModeToRestoreOnStartup { get; set; } = KeepAwakeMode.Off;

    public KeepAwakeMode LastActiveMode { get; set; } = DefaultActiveMode;

    public int DurationMinutes { get; set; } = KeepAwakeDurations.UnlimitedMinutes;

    public DateTime? CountdownEndsAtUtc { get; set; }

    [JsonIgnore]
    public TimeSpan? CountdownDuration =>
        DurationMinutes == KeepAwakeDurations.UnlimitedMinutes ? null : TimeSpan.FromMinutes(DurationMinutes);

    public static Settings FromJsonOrDefault(string json)
    {
        try
        {
            var settings = JsonSerializer.Deserialize<Settings>(json, JsonOptions) ?? new Settings();
            settings.ReplaceInvalidValuesWithDefaults();
            return settings;
        }
        catch (JsonException)
        {
            return new Settings();
        }
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    private void ReplaceInvalidValuesWithDefaults()
    {
        if (!Enum.IsDefined(ModeToRestoreOnStartup))
            ModeToRestoreOnStartup = KeepAwakeMode.Off;

        if (!Enum.IsDefined(LastActiveMode) || LastActiveMode == KeepAwakeMode.Off)
            LastActiveMode = DefaultActiveMode;

        if (!KeepAwakeDurations.IsSupported(DurationMinutes))
            DurationMinutes = KeepAwakeDurations.UnlimitedMinutes;
    }
}
