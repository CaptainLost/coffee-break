using Windows.Win32;

namespace CoffeeBreak.Tests;

public sealed class TrayWindowTests
{
    private static readonly TimeSpan MessageLoopTimeout = TimeSpan.FromSeconds(5);

    [Fact]
    public void Close_request_is_reported_so_the_app_can_shut_down()
    {
        var closeRequested = false;
        var loopEnded = false;

        var uiThread = new Thread(() =>
        {
            using var window = new TrayWindow();
            window.CloseRequested += () =>
            {
                closeRequested = true;
                window.Quit();
            };

            PInvoke.PostMessage(window.Handle, PInvoke.WM_CLOSE, default, default);
            window.Run();
            loopEnded = true;
        });

        uiThread.Start();
        var finished = uiThread.Join(MessageLoopTimeout);

        Assert.True(finished);
        Assert.True(closeRequested);
        Assert.True(loopEnded);
    }

    [Fact]
    public void Scheduled_tray_icon_retry_comes_due()
    {
        var retryDue = false;

        var uiThread = new Thread(() =>
        {
            using var window = new TrayWindow();
            window.TrayIconRetryDue += () =>
            {
                retryDue = true;
                window.CancelTrayIconRetry();
                window.Quit();
            };

            window.ScheduleTrayIconRetry();
            window.Run();
        });

        uiThread.Start();
        var finished = uiThread.Join(MessageLoopTimeout);

        Assert.True(finished);
        Assert.True(retryDue);
    }
}
