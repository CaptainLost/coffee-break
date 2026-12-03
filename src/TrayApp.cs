namespace CoffeeBreak;

internal sealed class TrayApp : IDisposable
{
    private const string FirstLaunchHint = "Right-click the cup to choose a mode. Double-click toggles on/off.";
    private const string TimeIsUpMessage = "Time is up - the computer can sleep and the display can turn off again.";

    private readonly SettingsStore _settingsStore = SettingsStore.ForCurrentUser();
    private readonly Settings _settings;
    private readonly Countdown _countdown = Countdown.UsingSystemUptime();
    private readonly TrayWindow _window = new();
    private readonly NotifyIcon _trayIcon;
    private readonly PopupMenu _menu = new();

    private Dictionary<KeepAwakeMode, NativeIcon> _iconsByMode = [];
    private int _iconSizeInPixels;
    private KeepAwakeMode _currentMode = KeepAwakeMode.Off;
    private bool _isShutDown;

    public TrayApp()
    {
        var isFirstLaunch = !_settingsStore.FileExists;
        _settings = _settingsStore.LoadOrDefault();
        _trayIcon = new NotifyIcon(_window.Handle, TrayWindow.TrayCallbackMessage);

        _window.TrayIconDoubleClicked += ToggleBetweenOffAndLastActiveMode;
        _window.ContextMenuRequested += ShowMenu;
        _window.TimerTicked += OnCountdownTick;
        _window.TrayIconSizeMayHaveChanged += RecreateIconsIfTraySizeChanged;
        _window.TaskbarRecreated += OnTaskbarRecreated;
        _window.SessionEnding += Shutdown;
        _window.CloseRequested += Shutdown;
        _window.TrayIconRetryDue += RefreshTrayIcon;

        RecreateIconsIfTraySizeChanged();
        RestoreStateFromLastSession();

        if (isFirstLaunch)
            _trayIcon.ShowBalloon(TrayTooltip.AppName, FirstLaunchHint, BalloonKind.Info);
    }

    public int Run() => _window.Run();

    private void RestoreStateFromLastSession()
    {
        var plan = SessionRestore.Plan(_settings, DateTime.UtcNow);
        Activate(plan.Mode, plan.CountdownDuration);
    }

    private void ShowMenu(int x, int y)
    {
        switch (_menu.Show(_window.Handle, TrayMenu.Build(CurrentMenuState()), x, y))
        {
            case TrayAction.SwitchMode switchMode:
                SwitchTo(switchMode.Mode);
                break;
            case TrayAction.ChangeDuration changeDuration:
                ChangeDuration(changeDuration.Minutes);
                break;
            case TrayAction.ToggleAutostart:
                ToggleAutostart();
                break;
            case TrayAction.Exit:
                Shutdown();
                break;
        }
    }

    private void SwitchTo(KeepAwakeMode mode) => Activate(mode, _settings.CountdownDuration);

    private void ToggleBetweenOffAndLastActiveMode() =>
        SwitchTo(_currentMode == KeepAwakeMode.Off ? _settings.LastActiveMode : KeepAwakeMode.Off);

    private void ChangeDuration(int minutes)
    {
        _settings.DurationMinutes = minutes;
        SwitchTo(_currentMode);
    }

    private void Activate(KeepAwakeMode mode, TimeSpan? countdownDuration)
    {
        PowerManager.ApplyOnCurrentThread(mode);
        _currentMode = mode;

        if (mode == KeepAwakeMode.Off || countdownDuration is null)
            _countdown.Stop();
        else
            _countdown.Start(countdownDuration.Value);

        if (_countdown.IsRunning)
            _window.StartTimer();
        else
            _window.StopTimer();

        if (mode != KeepAwakeMode.Off)
            _settings.LastActiveMode = mode;

        _settings.ModeToRestoreOnStartup = mode;
        _settings.CountdownEndsAtUtc = _countdown.Remaining is { } remaining ? DateTime.UtcNow + remaining : null;
        _settingsStore.TrySave(_settings);

        RefreshTrayIcon();
    }

    private void OnCountdownTick()
    {
        if (!_countdown.IsRunning)
        {
            _window.StopTimer();
            return;
        }

        if (!_countdown.HasElapsed)
        {
            RefreshTrayIcon();
            if (_menu.IsOpen)
                _menu.RefreshInformationTexts(TrayMenu.Build(CurrentMenuState()));
            return;
        }

        SwitchTo(KeepAwakeMode.Off);
        _trayIcon.ShowBalloon(TrayTooltip.AppName, TimeIsUpMessage, BalloonKind.Info);
    }

    private void ToggleAutostart()
    {
        try
        {
            Autostart.SetEnabled(!Autostart.IsEnabled);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            _trayIcon.ShowBalloon(TrayTooltip.AppName, $"Could not change autostart: {ex.Message}", BalloonKind.Error);
        }
    }

    private void OnTaskbarRecreated()
    {
        _trayIcon.Readd();
        RecreateIconsIfTraySizeChanged();
        RefreshTrayIcon();
    }

    private void RecreateIconsIfTraySizeChanged()
    {
        var size = TrayIconMetrics.CurrentSmallIconSizeOnPrimaryMonitor();
        if (size == _iconSizeInPixels)
            return;

        var previousIcons = _iconsByMode;
        _iconsByMode = Enum.GetValues<KeepAwakeMode>()
            .ToDictionary(mode => mode, mode => CupIconRenderer.CreateIcon(mode, size));
        _iconSizeInPixels = size;

        if (previousIcons.Count > 0)
            RefreshTrayIcon();

        DisposeIcons(previousIcons);
    }

    private TrayMenuState CurrentMenuState() =>
        new(_currentMode, _settings.DurationMinutes, CurrentCountdownStatus(), Autostart.IsEnabled);

    private CountdownStatus? CurrentCountdownStatus() =>
        _countdown.Remaining is { } remaining && _settings.CountdownEndsAtUtc is { } endsAtUtc
            ? new CountdownStatus(remaining, endsAtUtc.ToLocalTime(), DateTime.Now)
            : null;

    private void RefreshTrayIcon()
    {
        if (_isShutDown)
            return;

        _trayIcon.Show(_iconsByMode[_currentMode].Handle, TrayTooltip.Text(_currentMode, CurrentCountdownStatus()));

        if (_trayIcon.IsShown)
            _window.CancelTrayIconRetry();
        else
            _window.ScheduleTrayIconRetry();
    }

    private void Shutdown()
    {
        if (_isShutDown)
            return;

        _isShutDown = true;
        PowerManager.ApplyOnCurrentThread(KeepAwakeMode.Off);
        _window.StopTimer();
        _window.CancelTrayIconRetry();
        _trayIcon.Dispose();
        _window.Quit();
    }

    private static void DisposeIcons(Dictionary<KeepAwakeMode, NativeIcon> icons)
    {
        foreach (var icon in icons.Values)
            icon.Dispose();
    }

    public void Dispose()
    {
        _trayIcon.Dispose();
        _window.Dispose();
        DisposeIcons(_iconsByMode);
    }
}
