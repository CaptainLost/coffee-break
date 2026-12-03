using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak;

internal sealed unsafe class NotifyIcon(HWND owner, uint callbackMessage, ShellNotifySender send) : IDisposable
{
    private const uint IconId = 1;

    public NotifyIcon(HWND owner, uint callbackMessage)
        : this(owner, callbackMessage, SendToShell)
    {
    }

    public bool IsShown { get; private set; }

    public void Show(HICON icon, string tooltip)
    {
        var data = CreateData(
            NOTIFY_ICON_DATA_FLAGS.NIF_MESSAGE | NOTIFY_ICON_DATA_FLAGS.NIF_ICON | NOTIFY_ICON_DATA_FLAGS.NIF_TIP | NOTIFY_ICON_DATA_FLAGS.NIF_SHOWTIP);
        data.uCallbackMessage = callbackMessage;
        data.hIcon = icon;
        data.szTip = FitInto(tooltip, data.szTip.Length);

        if (IsShown)
        {
            send(NOTIFY_ICON_MESSAGE.NIM_MODIFY, ref data);
            return;
        }

        IsShown = send(NOTIFY_ICON_MESSAGE.NIM_ADD, ref data) || send(NOTIFY_ICON_MESSAGE.NIM_MODIFY, ref data);
        if (!IsShown)
            return;

        data.uVersion = PInvoke.NOTIFYICON_VERSION_4;
        send(NOTIFY_ICON_MESSAGE.NIM_SETVERSION, ref data);
    }

    public void Readd() => IsShown = false;

    public void ShowBalloon(string title, string text, BalloonKind kind)
    {
        if (!IsShown)
            return;

        var data = CreateData(NOTIFY_ICON_DATA_FLAGS.NIF_INFO);
        data.szInfoTitle = FitInto(title, data.szInfoTitle.Length);
        data.szInfo = FitInto(text, data.szInfo.Length);
        data.dwInfoFlags = kind == BalloonKind.Error ? NOTIFY_ICON_INFOTIP_FLAGS.NIIF_ERROR : NOTIFY_ICON_INFOTIP_FLAGS.NIIF_INFO;
        send(NOTIFY_ICON_MESSAGE.NIM_MODIFY, ref data);
    }

    public void Dispose()
    {
        var data = CreateData(0);
        send(NOTIFY_ICON_MESSAGE.NIM_DELETE, ref data);
        IsShown = false;
    }

    private NOTIFYICONDATAW CreateData(NOTIFY_ICON_DATA_FLAGS flags) => new()
    {
        cbSize = (uint)sizeof(NOTIFYICONDATAW),
        hWnd = owner,
        uID = IconId,
        uFlags = flags,
    };

    private static bool SendToShell(NOTIFY_ICON_MESSAGE message, ref NOTIFYICONDATAW data)
    {
        fixed (NOTIFYICONDATAW* dataPointer = &data)
            return PInvoke.Shell_NotifyIcon(message, dataPointer);
    }

    private static ReadOnlySpan<char> FitInto(string text, int bufferLength) =>
        text.AsSpan(0, Math.Min(text.Length, bufferLength - 1));
}
