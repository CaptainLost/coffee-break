using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        using var mutex = new Mutex(initiallyOwned: true, @"Local\CoffeeBreak.SingleInstance", out var isFirstInstance);
        if (!isFirstInstance)
        {
            PInvoke.MessageBox(
                HWND.Null,
                "Coffee Break is already running - look for the cup icon in the system tray.",
                TrayTooltip.AppName,
                MESSAGEBOX_STYLE.MB_OK | MESSAGEBOX_STYLE.MB_ICONINFORMATION);
            return 0;
        }

        using var trayApp = new TrayApp();
        return trayApp.Run();
    }
}
