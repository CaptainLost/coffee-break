using Microsoft.Win32;

namespace CoffeeBreak;

internal sealed class TrayApp : ApplicationContext
{
    private const string AppName = "Coffee Break";
    private const int BalloonTimeoutMilliseconds = 5000;

    private readonly SettingsStore _settingsStore = SettingsStore.ForCurrentUser();
    private readonly Settings _settings;
    private readonly Countdown _countdown = Countdown.UsingSystemUptime();
    private readonly System.Windows.Forms.Timer _countdownTicker = new() { Interval = 1000 };
    private readonly SynchronizationContext _uiContext;
    private readonly Font _menuHeaderFont;
    private readonly NotifyIcon _trayIcon;

    private readonly ToolStripMenuItem _offItem;
    private readonly ToolStripMenuItem _keepSystemAwakeItem;
    private readonly ToolStripMenuItem _keepSystemAndDisplayAwakeItem;
    private readonly ToolStripMenuItem _durationMenu;
    private readonly ToolStripMenuItem _remainingTimeItem;
    private readonly ToolStripMenuItem _autostartItem;

    private Dictionary<KeepAwakeMode, Icon> _iconsByMode = [];
    private int _iconSizeInPixels;
    private KeepAwakeMode _currentMode = KeepAwakeMode.Off;

    public TrayApp()
    {
        var isFirstLaunch = !_settingsStore.FileExists;
        _settings = _settingsStore.LoadOrDefault();

        _offItem = new ToolStripMenuItem("Off — normal Windows behavior", null, (_, _) => SwitchTo(KeepAwakeMode.Off));
        _keepSystemAwakeItem = new ToolStripMenuItem("Keep computer awake (display may turn off)", null, (_, _) => SwitchTo(KeepAwakeMode.KeepSystemAwake));
        _keepSystemAndDisplayAwakeItem = new ToolStripMenuItem("Keep computer and display awake", null, (_, _) => SwitchTo(KeepAwakeMode.KeepSystemAndDisplayAwake));
        _durationMenu = new ToolStripMenuItem("Duration");
        _remainingTimeItem = new ToolStripMenuItem { Enabled = false, Visible = false };
        _autostartItem = new ToolStripMenuItem("Start with Windows", null, (_, _) => ToggleAutostart());

        foreach (var (label, minutes) in KeepAwakeDurations.Options)
            _durationMenu.DropDownItems.Add(new ToolStripMenuItem(label, null, (_, _) => ChangeDuration(minutes)) { Tag = minutes });

        var menu = new ContextMenuStrip();
        _menuHeaderFont = new Font(menu.Font, FontStyle.Bold);
        menu.Items.AddRange(
        [
            new ToolStripLabel(AppName) { Font = _menuHeaderFont },
            new ToolStripSeparator(),
            _offItem,
            _keepSystemAwakeItem,
            _keepSystemAndDisplayAwakeItem,
            new ToolStripSeparator(),
            _durationMenu,
            _remainingTimeItem,
            new ToolStripSeparator(),
            _autostartItem,
            new ToolStripSeparator(),
            new ToolStripMenuItem("Exit", null, (_, _) => ExitThread()),
        ]);
        menu.Opening += (_, _) => RefreshMenu();

        _uiContext = SynchronizationContext.Current
            ?? throw new InvalidOperationException("TrayApp must be created on a WinForms UI thread.");

        _trayIcon = new NotifyIcon { ContextMenuStrip = menu };
        _trayIcon.MouseDoubleClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                ToggleBetweenOffAndLastActiveMode();
        };

        _countdownTicker.Tick += (_, _) => OnCountdownTick();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        RecreateIconsIfTraySizeChanged();
        RestoreStateFromLastSession();
        _trayIcon.Visible = true;

        if (isFirstLaunch)
            _trayIcon.ShowBalloonTip(BalloonTimeoutMilliseconds, AppName,
                "Right-click the cup to choose a mode. Double-click toggles on/off.",
                ToolTipIcon.Info);
    }

    private void RestoreStateFromLastSession()
    {
        var plan = SessionRestore.Plan(_settings, DateTime.UtcNow);
        Activate(plan.Mode, plan.CountdownDuration);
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

        _countdownTicker.Enabled = _countdown.IsRunning;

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
            _countdownTicker.Stop();
            return;
        }

        if (!_countdown.HasElapsed)
        {
            RefreshTrayIcon();
            return;
        }

        SwitchTo(KeepAwakeMode.Off);
        _trayIcon.ShowBalloonTip(BalloonTimeoutMilliseconds, AppName,
            "Time is up — the computer can sleep and the display can turn off again.",
            ToolTipIcon.Info);
    }

    private void ToggleAutostart()
    {
        try
        {
            Autostart.SetEnabled(!Autostart.IsEnabled);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            _trayIcon.ShowBalloonTip(BalloonTimeoutMilliseconds, AppName, $"Could not change autostart: {ex.Message}", ToolTipIcon.Error);
        }
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        _uiContext.Post(_ => RecreateIconsIfTraySizeChanged(), null);

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e) =>
        _uiContext.Post(_ => RecreateIconsIfTraySizeChanged(), null);

    private void RecreateIconsIfTraySizeChanged()
    {
        var size = TrayIconMetrics.CurrentSmallIconSizeOnPrimaryMonitor();
        if (size == _iconSizeInPixels)
            return;

        var previousIcons = _iconsByMode;
        _iconsByMode = Enum.GetValues<KeepAwakeMode>()
            .ToDictionary(mode => mode, mode => IconFactory.CreateCupIcon(mode, size));
        _iconSizeInPixels = size;

        _trayIcon.Icon = _iconsByMode[_currentMode];
        DisposeIcons(previousIcons);
    }

    private void RefreshTrayIcon()
    {
        _trayIcon.Icon = _iconsByMode[_currentMode];

        var statusText = _currentMode switch
        {
            KeepAwakeMode.KeepSystemAwake => "computer stays awake",
            KeepAwakeMode.KeepSystemAndDisplayAwake => "computer and display stay awake",
            _ => "off",
        };

        _trayIcon.Text = _countdown.Remaining is { } remaining
            ? $"{AppName}: {statusText}\nRemaining: {Countdown.FormatAsHoursMinutesSeconds(remaining)}"
            : $"{AppName}: {statusText}";
    }

    private void RefreshMenu()
    {
        _offItem.Checked = _currentMode == KeepAwakeMode.Off;
        _keepSystemAwakeItem.Checked = _currentMode == KeepAwakeMode.KeepSystemAwake;
        _keepSystemAndDisplayAwakeItem.Checked = _currentMode == KeepAwakeMode.KeepSystemAndDisplayAwake;

        foreach (ToolStripMenuItem durationItem in _durationMenu.DropDownItems)
            durationItem.Checked = (int)durationItem.Tag! == _settings.DurationMinutes;

        var remaining = _countdown.Remaining;
        _remainingTimeItem.Visible = remaining is not null;
        if (remaining is not null)
            _remainingTimeItem.Text = $"Remaining: {Countdown.FormatAsHoursMinutesSeconds(remaining.Value)}";

        _autostartItem.Checked = Autostart.IsEnabled;
    }

    private static void DisposeIcons(Dictionary<KeepAwakeMode, Icon> icons)
    {
        foreach (var icon in icons.Values)
            icon.Dispose();
    }

    protected override void ExitThreadCore()
    {
        PowerManager.ApplyOnCurrentThread(KeepAwakeMode.Off);
        _countdownTicker.Stop();
        _trayIcon.Visible = false;
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            _countdownTicker.Dispose();
            _trayIcon.ContextMenuStrip?.Dispose();
            _trayIcon.Dispose();
            _menuHeaderFont.Dispose();
            DisposeIcons(_iconsByMode);
        }

        base.Dispose(disposing);
    }
}
