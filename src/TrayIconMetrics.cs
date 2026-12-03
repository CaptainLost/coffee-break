using Windows.Win32;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.HiDpi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak;

internal static class TrayIconMetrics
{
    private const int DpiAwareMetricsBuild = 14393;

    public static unsafe int CurrentSmallIconSizeOnPrimaryMonitor()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, DpiAwareMetricsBuild))
            return PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXSMICON);

        var primaryMonitor = PInvoke.MonitorFromPoint(default, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTOPRIMARY);

        uint dpi;
        uint unusedVerticalDpi;
        if (PInvoke.GetDpiForMonitor(primaryMonitor, MONITOR_DPI_TYPE.MDT_EFFECTIVE_DPI, &dpi, &unusedVerticalDpi).Succeeded)
        {
            var size = PInvoke.GetSystemMetricsForDpi(SYSTEM_METRICS_INDEX.SM_CXSMICON, dpi);
            if (size > 0)
                return size;
        }

        return PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXSMICON);
    }
}
