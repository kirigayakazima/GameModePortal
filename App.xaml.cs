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
    private bool _isExiting;

    static App()
    {
        // Set SoftwareOnly BEFORE Application initializes wpfgfx/D3D9 (avoids loading 135MB NVIDIA D3D9/shader compiler!)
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
            // Wait briefly in case we are handing off during RestartAsAdmin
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

        _engine = new PortalEngine();
        ThemeManager.Apply(_engine.Config.Theme);
        _engine.TelemetryUpdated += OnEngineTelemetry;
        _engine.StatusNotification += OnEngineNotification;

        ShowMainWindow();

        // Create Win32 tray host after MainWindow so MainWindow stays the primary HWND
        _trayIcon = new Win32TrayIcon();
        _trayIcon.OpenRequested += () => Dispatcher.BeginInvoke(ShowMainWindow);
        _trayIcon.ToggleModeRequested += () =>
        {
            if (_engine == null) return;
            if (_engine.InGameMode) _engine.ExitGameMode("托盘");
            else _engine.EnterGameMode("手动", allowCleanMem: true);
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
    }

    public void ShowMainWindow()
    {
        if (_isExiting || _engine == null) return;
        _trayIcon?.Hide();

        if (_mainWindow == null)
        {
            _mainWindow = new MainWindow(_engine, HideToTray, ExitCompletely);
            MainWindow = _mainWindow;
            _mainWindow.Closed += (_, _) => _mainWindow = null;
            _mainWindow.Show();
        }
        else
        {
            if (_mainWindow.WindowState == WindowState.Minimized)
                _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        }
    }

    public void HideToTray()
    {
        if (_isExiting) return;

        _trayIcon?.Show("已隐藏到托盘后台", "窗口已释放（0 MB 显存），单击托盘图标可秒开。");

        if (_mainWindow != null)
        {
            _mainWindow.AllowCloseWithoutExit = true;
            _mainWindow.Close();
            _mainWindow = null;
        }

        Task.Run(async () =>
        {
            await Task.Delay(300);
            ProcessThrottler.TrimSelfWorkingSet();
        });
    }

    private void OnEngineTelemetry(TelemetryFrame frame)
    {
        if (_trayIcon == null) return;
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

        if (_mainWindow != null)
        {
            _mainWindow.AllowCloseWithoutExit = true;
            _mainWindow.Close();
            _mainWindow = null;
        }

        _trayIcon?.Dispose();
        _trayIcon = null;
        _engine?.Dispose();
        _showEvent?.Dispose();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();

        Shutdown();
    }
}
