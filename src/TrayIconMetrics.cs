using System.Runtime.InteropServices;

namespace CoffeeBreak;

internal static class TrayIconMetrics
{
    private const int SmallIconWidthMetricIndex = 49;
    private const uint FallBackToPrimaryMonitor = 1;
    private const int EffectiveDpiType = 0;
    private const int SuccessHResult = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr MonitorFromPoint(NativePoint point, uint flags);

    [DllImport("shcore.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetDpiForMonitor(IntPtr monitor, int dpiType, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);

    public static int CurrentSmallIconSizeOnPrimaryMonitor()
    {
        var primaryMonitor = MonitorFromPoint(new NativePoint(), FallBackToPrimaryMonitor);
        if (GetDpiForMonitor(primaryMonitor, EffectiveDpiType, out var dpi, out _) != SuccessHResult)
            return SystemInformation.SmallIconSize.Width;

        var size = GetSystemMetricsForDpi(SmallIconWidthMetricIndex, dpi);
        return size > 0 ? size : SystemInformation.SmallIconSize.Width;
    }
}
