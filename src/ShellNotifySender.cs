using Windows.Win32.UI.Shell;

namespace CoffeeBreak;

internal delegate bool ShellNotifySender(NOTIFY_ICON_MESSAGE message, ref NOTIFYICONDATAW data);
