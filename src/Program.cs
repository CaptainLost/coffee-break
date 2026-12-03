namespace CoffeeBreak;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var mutex = new Mutex(initiallyOwned: true, @"Local\CoffeeBreak.SingleInstance", out var isFirstInstance);
        if (!isFirstInstance)
        {
            MessageBox.Show(
                "Coffee Break is already running — look for the cup icon in the system tray.",
                "Coffee Break", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var trayApp = new TrayApp();
        Application.Run(trayApp);
    }
}
