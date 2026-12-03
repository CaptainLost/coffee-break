using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak.Tests;

public sealed class NotifyIconTests
{
    private sealed class FakeShell
    {
        public HashSet<NOTIFY_ICON_MESSAGE> Failing { get; } = [];

        public List<NOTIFY_ICON_MESSAGE> Sent { get; } = [];

        public bool Send(NOTIFY_ICON_MESSAGE message, ref NOTIFYICONDATAW data)
        {
            Sent.Add(message);
            return !Failing.Contains(message);
        }
    }

    private static NotifyIcon CreateIcon(FakeShell shell) => new(HWND.Null, 0x8001, shell.Send);

    [Fact]
    public void Icon_that_was_added_despite_a_failed_add_is_kept_in_sync()
    {
        var shell = new FakeShell { Failing = { NOTIFY_ICON_MESSAGE.NIM_ADD } };
        using var icon = CreateIcon(shell);

        icon.Show(HICON.Null, "Coffee Break: off");

        Assert.True(icon.IsShown);
        Assert.Contains(NOTIFY_ICON_MESSAGE.NIM_MODIFY, shell.Sent);
        Assert.Contains(NOTIFY_ICON_MESSAGE.NIM_SETVERSION, shell.Sent);
    }

    [Fact]
    public void Icon_is_not_shown_when_the_taskbar_rejects_it()
    {
        var shell = new FakeShell { Failing = { NOTIFY_ICON_MESSAGE.NIM_ADD, NOTIFY_ICON_MESSAGE.NIM_MODIFY } };
        using var icon = CreateIcon(shell);

        icon.Show(HICON.Null, "Coffee Break: off");

        Assert.False(icon.IsShown);
    }

    [Fact]
    public void Next_show_retries_adding_after_a_rejection()
    {
        var shell = new FakeShell { Failing = { NOTIFY_ICON_MESSAGE.NIM_ADD, NOTIFY_ICON_MESSAGE.NIM_MODIFY } };
        using var icon = CreateIcon(shell);
        icon.Show(HICON.Null, "Coffee Break: off");
        shell.Failing.Clear();
        shell.Sent.Clear();

        icon.Show(HICON.Null, "Coffee Break: off");

        Assert.True(icon.IsShown);
        Assert.Equal(NOTIFY_ICON_MESSAGE.NIM_ADD, shell.Sent[0]);
    }

    [Fact]
    public void Dispose_removes_the_icon_even_if_it_never_reported_as_shown()
    {
        var shell = new FakeShell { Failing = { NOTIFY_ICON_MESSAGE.NIM_ADD, NOTIFY_ICON_MESSAGE.NIM_MODIFY } };
        var icon = CreateIcon(shell);
        icon.Show(HICON.Null, "Coffee Break: off");

        icon.Dispose();

        Assert.Equal(NOTIFY_ICON_MESSAGE.NIM_DELETE, shell.Sent[^1]);
    }
}
