using Windows.Win32;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak;

internal sealed class NativeIcon(HICON handle) : IDisposable
{
    public HICON Handle { get; private set; } = handle;

    public void Dispose()
    {
        if (Handle.IsNull)
            return;

        PInvoke.DestroyIcon(Handle);
        Handle = HICON.Null;
    }
}
