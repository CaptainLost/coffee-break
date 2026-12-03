namespace CoffeeBreak.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "CoffeeBreak.Tests", Guid.NewGuid().ToString("N"));

    private string SettingsFilePath => Path.Combine(_directory, "nested", "settings.json");

    [Fact]
    public void Missing_file_loads_defaults()
    {
        var store = new SettingsStore(SettingsFilePath);

        Assert.False(store.FileExists);
        Assert.Equal(KeepAwakeMode.Off, store.LoadOrDefault().ModeToRestoreOnStartup);
    }

    [Fact]
    public void Saved_settings_are_loaded_back_and_missing_directories_are_created()
    {
        var store = new SettingsStore(SettingsFilePath);

        store.TrySave(new Settings { ModeToRestoreOnStartup = KeepAwakeMode.KeepSystemAwake, DurationMinutes = 30 });

        Assert.True(store.FileExists);
        var loaded = store.LoadOrDefault();
        Assert.Equal(KeepAwakeMode.KeepSystemAwake, loaded.ModeToRestoreOnStartup);
        Assert.Equal(30, loaded.DurationMinutes);
    }

    [Fact]
    public void Corrupted_file_loads_defaults()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsFilePath)!);
        File.WriteAllText(SettingsFilePath, """{ "ModeToRestoreOnStartup": 7 }""");

        var loaded = new SettingsStore(SettingsFilePath).LoadOrDefault();

        Assert.Equal(KeepAwakeMode.Off, loaded.ModeToRestoreOnStartup);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
