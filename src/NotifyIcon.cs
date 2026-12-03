using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak;

internal sealed unsafe class NotifyIcon(HWND owner, uint callbackMessage) : IDisposable
{
    private const uint IconId = 1;

    private bool _isAdded;

    public void Show(HICON icon, string tooltip)
    {
        var data = CreateData(
            NOTIFY_ICON_DATA_FLAGS.NIF_MESSAGE | NOTIFY_ICON_DATA_FLAGS.NIF_ICON | NOTIFY_ICON_DATA_FLAGS.NIF_TIP | NOTIFY_ICON_DATA_FLAGS.NIF_SHOWTIP);
        data.uCallbackMessage = callbackMessage;
        data.hIcon = icon;
        data.szTip = FitInto(tooltip, data.szTip.Length);

        if (_isAdded)
        {
            PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_MODIFY, &data);
            return;
        }

        _isAdded = PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_ADD, &data);
        if (!_isAdded)
            return;

        data.uVersion = PInvoke.NOTIFYICON_VERSION_4;
        PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_SETVERSION, &data);
    }

    public void Readd() => _isAdded = false;

    public void ShowBalloon(string title, string text, BalloonKind kind)
    {
        if (!_isAdded)
            return;

        var data = CreateData(NOTIFY_ICON_DATA_FLAGS.NIF_INFO);
        data.szInfoTitle = FitInto(title, data.szInfoTitle.Length);
        data.szInfo = FitInto(text, data.szInfo.Length);
        data.dwInfoFlags = kind == BalloonKind.Error ? NOTIFY_ICON_INFOTIP_FLAGS.NIIF_ERROR : NOTIFY_ICON_INFOTIP_FLAGS.NIIF_INFO;
        PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_MODIFY, &data);
    }

    public void Dispose()
    {
        if (!_isAdded)
            return;

        var data = CreateData(0);
        PInvoke.Shell_NotifyIcon(NOTIFY_ICON_MESSAGE.NIM_DELETE, &data);
        _isAdded = false;
    }

    private NOTIFYICONDATAW CreateData(NOTIFY_ICON_DATA_FLAGS flags) => new()
    {
        cbSize = (uint)sizeof(NOTIFYICONDATAW),
        hWnd = owner,
        uID = IconId,
        uFlags = flags,
    };

    private static ReadOnlySpan<char> FitInto(string text, int bufferLength) =>
        text.AsSpan(0, Math.Min(text.Length, bufferLength - 1));
}
