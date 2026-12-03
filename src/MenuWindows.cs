using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak;

internal static class MenuWindows
{
    private const string MenuWindowClass = "#32768";

    public static unsafe IReadOnlyList<HWND> Showing(HMENU menu)
    {
        var currentThread = PInvoke.GetCurrentThreadId();
        List<HWND> showing = [];
        var window = HWND.Null;
        while (!(window = PInvoke.FindWindowEx(HWND.Null, window, MenuWindowClass, null)).IsNull)
        {
            if (PInvoke.GetWindowThreadProcessId(window, null) != currentThread)
                continue;

            var shownMenu = PInvoke.SendMessage(window, PInvoke.MN_GETHMENU, default, default);
            if (shownMenu.Value == (nint)menu.Value)
                showing.Add(window);
        }

        return showing;
    }
}
