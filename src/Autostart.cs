using Microsoft.Win32;

namespace CoffeeBreak;

internal static class Autostart
{
    private const string CurrentUserRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "CoffeeBreak";

    private static string LaunchCommand => $"\"{Environment.ProcessPath}\"";

    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(CurrentUserRunKey);
            return key?.GetValue(ValueName) is string value
                && string.Equals(value, LaunchCommand, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(CurrentUserRunKey);
        if (enabled)
            key.SetValue(ValueName, LaunchCommand);
        else
            key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
