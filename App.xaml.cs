using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using GameModePortal.Core;

namespace GameModePortal;

public partial class App : Application
{
    private const string SingleInstanceMutexName = "Local\\GameModePortal_SingleInstance_v2";
    private const string ShowEventName = "Local\\GameModePortal_ShowWindow_v2";

    private Mutex? _mutex;
    private EventWaitHandle? _showEvent;
    private PortalEngine? _engine;
    private Win32TrayIcon? _trayIcon;
    private MainWindow? _mainWindow;
    private bool _shownTrayHintOnce;
    private bool _isExiting;

    static App()
    {
        // Set SoftwareOnly BEFORE Application initializes wpfgfx/D3D9 (0 MB GPU VRAM!)
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Fast-path headless elevated memory purge helper (invoked by non-admin instance via UAC)
        if (e.Args.Any(a => string.Equals(a, "--clean-only", StringComparison.OrdinalIgnoreCase)))
        {
            int okStages = NativeMemoryCleaner.ExecuteKernelPurgeInProcess();
            Environment.ExitCode = okStages > 0 ? 0 : 1;
            Shutdown(Environment.ExitCode);
            return;
        }

        _mutex = new Mutex(false, SingleInstanceMutexName);
        bool hasMutex = false;
        try
        {
            hasMutex = _mutex.WaitOne(e.Args.Contains("--elevate-handoff") ? 3000 : 0);
        }
        catch (AbandonedMutexException)
        {
            hasMutex = true;
        }
        if (!hasMutex)
        {
            try
            {
                using var evt = EventWaitHandle.OpenExisting(ShowEventName);
                evt.Set();
            }
            catch { }
            Shutdown();
            return;
        }

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        ThreadPool.RegisterWaitForSingleObject(_showEvent, (_, _) =>
        {
            Dispatcher.BeginInvoke(ShowMainWindow);
        }, null, -1, false);

        bool startInTray = e.Args.Any(a => string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));

        _engine = new PortalEngine();
        ThemeManager.Apply(_engine.Config.Theme);
        _engine.TelemetryUpdated += OnEngineTelemetry;
        _engine.StatusNotification += OnEngineNotification;

        // Keep tray icon always visible so right-click -> Exit is always accessible
        _trayIcon = new Win32TrayIcon();
        _trayIcon.OpenRequested += () => Dispatcher.BeginInvoke(ShowMainWindow);
        _trayIcon.ToggleModeRequested += () =>
        {
            if (_engine == null) return;
            Task.Run(() =>
            {
                if (_engine.InGameMode) _engine.ExitGameMode("托盘");
                else _engine.EnterGameMode("手动", allowCleanMem: true);
            });
        };
        _trayIcon.CleanMemoryRequested += () =>
        {
            if (_engine == null) return;
            Task.Run(() =>
            {
                var res = _engine.CleanMemoryOnce(allowElevate: true);
                Dispatcher.BeginInvoke(() => _trayIcon?.ShowBalloon("内核内存清理", res.Summary));
            });
        };
        _trayIcon.ExitRequested += () => Dispatcher.BeginInvoke(ExitCompletely);
        _trayIcon.Show();

        if (!startInTray)
        {
            ShowMainWindow();
        }
        else
        {
            // Trim idle memory right after silent boot into tray (0 MB VRAM, ~10 MB RAM)
            Task.Run(async () =>
            {
                await Task.Delay(1500);
                ProcessThrottler.TrimSelfWorkingSet();
            });
        }
    }

    public void ShowMainWindow()
    {
        if (_isExiting || _engine == null) return;

        if (_mainWindow == null)
        {
            _mainWindow = new MainWindow(_engine, ExitCompletely);
            MainWindow = _mainWindow;
            _mainWindow.Closed += OnMainWindowClosed;
            _mainWindow.Show();
        }
        else
        {
            if (_mainWindow.WindowState == WindowState.Minimized)
                _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        }
    }

    private void OnMainWindowClosed(object? sender, EventArgs e)
    {
        _mainWindow = null;
        if (_isExiting) return;

        // Window closed via × -> gracefully stay in system tray with 0 MB VRAM!
        if (_trayIcon != null)
        {
            if (!_trayIcon.IsVisible) _trayIcon.Show();
            if (!_shownTrayHintOnce)
            {
                _shownTrayHintOnce = true;
                _trayIcon.ShowBalloon("已退至托盘后台", "主界面已释放（0 MB 显存），单击托盘图标可秒开，右键可彻底退出。");
            }
        }

        Task.Run(async () =>
        {
            await Task.Delay(300);
            ProcessThrottler.TrimSelfWorkingSet();
        });
    }

    private void OnEngineTelemetry(TelemetryFrame frame)
    {
        if (_trayIcon == null || _isExiting) return;
        string modeLabel = frame.InGameMode ? $"游戏模式({frame.ModeReason})" : "日常模式";
        string tip = frame.Gpu.Available
            ? $"游戏模式门户 · {modeLabel} | GPU {frame.Gpu.Watts:F0}W | 显存 {frame.Gpu.UsedMb}/{frame.Gpu.TotalMb}M"
            : $"游戏模式门户 · {modeLabel}";

        Dispatcher.BeginInvoke(() => _trayIcon?.UpdateState(frame.InGameMode, tip));
    }

    private void OnEngineNotification(string msg, bool isSuccess)
    {
        if (_mainWindow == null && _trayIcon?.IsVisible == true)
        {
            Dispatcher.BeginInvoke(() => _trayIcon?.ShowBalloon("游戏模式门户", msg));
        }
    }

    public void ExitCompletely()
    {
        if (_isExiting) return;
        _isExiting = true;

        var win = _mainWindow;
        _mainWindow = null;
        if (win != null)
        {
            win.Closed -= OnMainWindowClosed;
            try { win.Close(); } catch { }
        }

        try { _trayIcon?.Dispose(); } catch { }
        _trayIcon = null;

        // Dispose engine asynchronously with short timeout so shutdown never hangs UI thread
        var eng = _engine;
        _engine = null;
        if (eng != null)
        {
            eng.TelemetryUpdated -= OnEngineTelemetry;
            eng.StatusNotification -= OnEngineNotification;
            Task.Run(() => { try { eng.Dispose(); } catch { } }).Wait(400);
        }

        try { _showEvent?.Dispose(); } catch { }
        try { _mutex?.ReleaseMutex(); } catch { }
        try { _mutex?.Dispose(); } catch { }

        Shutdown(0);
    }
}
