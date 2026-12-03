using System.Runtime.InteropServices;

namespace CoffeeBreak;

internal enum KeepAwakeMode
{
    Off,
    KeepSystemAwake,
    KeepSystemAndDisplayAwake,
}

internal static class PowerManager
{
    [Flags]
    private enum ExecutionState : uint
    {
        SystemRequired = 0x00000001,
        DisplayRequired = 0x00000002,
        Continuous = 0x80000000,
    }

    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern ExecutionState SetThreadExecutionState(ExecutionState flags);

    public static void ApplyOnCurrentThread(KeepAwakeMode mode)
    {
        var flags = mode switch
        {
            KeepAwakeMode.KeepSystemAwake => ExecutionState.Continuous | ExecutionState.SystemRequired,
            KeepAwakeMode.KeepSystemAndDisplayAwake => ExecutionState.Continuous | ExecutionState.SystemRequired | ExecutionState.DisplayRequired,
            _ => ExecutionState.Continuous,
        };

        if (SetThreadExecutionState(flags) == 0)
            throw new InvalidOperationException("SetThreadExecutionState failed.");
    }
}
