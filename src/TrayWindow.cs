using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak;

internal sealed unsafe class TrayWindow : IDisposable
{
    public const uint TrayCallbackMessage = PInvoke.WM_APP + 1;

    private const string WindowClassName = "CoffeeBreak.TrayWindow";
    private const uint KeyboardSelectNotification = 0x0401;
    private const nuint CountdownTimerId = 1;
    private const uint CountdownTimerIntervalMilliseconds = 1000;
    private const nuint TrayIconRetryTimerId = 2;
    private const uint TrayIconRetryIntervalMilliseconds = 2000;

    private readonly uint _taskbarCreatedMessage;
    private readonly HINSTANCE _instance;
    private GCHandle _self;
    private ExceptionDispatchInfo? _failure;

    public TrayWindow()
    {
        _taskbarCreatedMessage = PInvoke.RegisterWindowMessage("TaskbarCreated");
        _instance = (HINSTANCE)PInvoke.GetModuleHandle(default(PCWSTR)).Value;

        fixed (char* className = WindowClassName)
        {
            var windowClass = new WNDCLASSEXW
            {
                cbSize = (uint)sizeof(WNDCLASSEXW),
                lpfnWndProc = &WindowProcedure,
                hInstance = _instance,
                lpszClassName = className,
            };

            if (PInvoke.RegisterClassEx(&windowClass) == 0)
                throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not register the tray window class.");

            Handle = PInvoke.CreateWindowEx(0, className, className, 0, 0, 0, 0, 0, HWND.Null, HMENU.Null, _instance, null);
        }

        if (Handle.IsNull)
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "Could not create the tray window.");

        _self = GCHandle.Alloc(this);
        PInvoke.SetWindowLongPtr(Handle, WINDOW_LONG_PTR_INDEX.GWLP_USERDATA, GCHandle.ToIntPtr(_self));
    }

    public event Action? TrayIconDoubleClicked;

    public event Action<int, int>? ContextMenuRequested;

    public event Action? TimerTicked;

    public event Action? TrayIconSizeMayHaveChanged;

    public event Action? TaskbarRecreated;

    public event Action? SessionEnding;

    public event Action? CloseRequested;

    public event Action? TrayIconRetryDue;

    public HWND Handle { get; private set; }

    public int Run()
    {
        MSG message;
        int result;
        while ((result = PInvoke.GetMessage(&message, HWND.Null, 0, 0).Value) > 0)
        {
            PInvoke.TranslateMessage(&message);
            PInvoke.DispatchMessage(&message);
        }

        _failure?.Throw();

        if (result == -1)
            throw new Win32Exception(Marshal.GetLastPInvokeError(), "The message loop failed.");

        return (int)message.wParam.Value;
    }

    public void Quit() => PInvoke.PostQuitMessage(0);

    public void StartTimer() => PInvoke.SetTimer(Handle, CountdownTimerId, CountdownTimerIntervalMilliseconds, null);

    public void StopTimer() => PInvoke.KillTimer(Handle, CountdownTimerId);

    public void ScheduleTrayIconRetry() => PInvoke.SetTimer(Handle, TrayIconRetryTimerId, TrayIconRetryIntervalMilliseconds, null);

    public void CancelTrayIconRetry() => PInvoke.KillTimer(Handle, TrayIconRetryTimerId);

    public void Dispose()
    {
        if (!Handle.IsNull)
        {
            PInvoke.SetWindowLongPtr(Handle, WINDOW_LONG_PTR_INDEX.GWLP_USERDATA, 0);
            PInvoke.DestroyWindow(Handle);
            Handle = HWND.Null;
            fixed (char* className = WindowClassName)
                PInvoke.UnregisterClass(className, _instance);
        }

        if (_self.IsAllocated)
            _self.Free();
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static LRESULT WindowProcedure(HWND window, uint message, WPARAM wParam, LPARAM lParam)
    {
        var stored = PInvoke.GetWindowLongPtr(window, WINDOW_LONG_PTR_INDEX.GWLP_USERDATA);
        if (stored == 0 || GCHandle.FromIntPtr(stored).Target is not TrayWindow owner)
            return PInvoke.DefWindowProc(window, message, wParam, lParam);

        try
        {
            return owner.HandleMessage(message, wParam, lParam);
        }
        catch (Exception exception)
        {
            owner._failure ??= ExceptionDispatchInfo.Capture(exception);
            PInvoke.PostQuitMessage(1);
            return default;
        }
    }

    private LRESULT HandleMessage(uint message, WPARAM wParam, LPARAM lParam)
    {
        if (message == _taskbarCreatedMessage)
        {
            TaskbarRecreated?.Invoke();
            return default;
        }

        switch (message)
        {
            case TrayCallbackMessage:
                HandleTrayCallback(wParam, lParam);
                return default;
            case PInvoke.WM_TIMER when wParam.Value == CountdownTimerId:
                TimerTicked?.Invoke();
                return default;
            case PInvoke.WM_TIMER when wParam.Value == TrayIconRetryTimerId:
                TrayIconRetryDue?.Invoke();
                return default;
            case PInvoke.WM_DPICHANGED or PInvoke.WM_SETTINGCHANGE or PInvoke.WM_DISPLAYCHANGE:
                TrayIconSizeMayHaveChanged?.Invoke();
                break;
            case PInvoke.WM_ENDSESSION when wParam.Value != 0:
                SessionEnding?.Invoke();
                return default;
            case PInvoke.WM_CLOSE:
                CloseRequested?.Invoke();
                return default;
        }

        return PInvoke.DefWindowProc(Handle, message, wParam, lParam);
    }

    private void HandleTrayCallback(WPARAM wParam, LPARAM lParam)
    {
        var notification = (uint)(lParam.Value & 0xFFFF);
        var x = (short)(wParam.Value & 0xFFFF);
        var y = (short)((wParam.Value >> 16) & 0xFFFF);

        switch (notification)
        {
            case PInvoke.WM_LBUTTONDBLCLK:
                TrayIconDoubleClicked?.Invoke();
                break;
            case PInvoke.WM_CONTEXTMENU or KeyboardSelectNotification:
                ContextMenuRequested?.Invoke(x, y);
                break;
        }
    }
}
