namespace CoffeeBreak;

internal sealed class SettingsStore(string filePath)
{
    public static SettingsStore ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CoffeeBreak", "settings.json"));

    public bool FileExists => File.Exists(filePath);

    public Settings LoadOrDefault()
    {
        try
        {
            return File.Exists(filePath)
                ? Settings.FromJsonOrDefault(File.ReadAllText(filePath))
                : new Settings();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new Settings();
        }
    }

    public void TrySave(Settings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllText(filePath, settings.ToJson());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
