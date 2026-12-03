using System.Runtime.InteropServices;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak.Tests;

public sealed class MenuWindowsTests
{
    private static readonly TimeSpan SearchTimeout = TimeSpan.FromSeconds(3);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateWindowEx(uint exStyle, string className, string? windowName, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);

    [DllImport("user32.dll")]
    private static extern bool DestroyWindow(nint window);

    [Fact]
    public void Finding_our_open_menu_skips_menu_windows_of_unresponsive_threads()
    {
        using var unresponsiveWindowReady = new ManualResetEventSlim();
        using var releaseUnresponsiveThread = new ManualResetEventSlim();
        var unresponsiveThread = new Thread(() =>
        {
            var menuWindow = CreateWindowEx(0, "#32768", null, 0, 0, 0, 0, 0, 0, 0, 0, 0);
            unresponsiveWindowReady.Set();
            releaseUnresponsiveThread.Wait();
            DestroyWindow(menuWindow);
        });
        unresponsiveThread.Start();
        unresponsiveWindowReady.Wait();

        var search = new Thread(() => MenuWindows.Showing((HMENU)(nint)1));
        search.Start();
        var finished = search.Join(SearchTimeout);

        releaseUnresponsiveThread.Set();
        unresponsiveThread.Join();
        search.Join();
        Assert.True(finished);
    }
}
