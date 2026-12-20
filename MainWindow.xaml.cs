using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using GameModePortal.Core;

namespace GameModePortal;

public sealed class LeftItemVm
{
    public required string Name { get; init; }
    public required int Count { get; init; }
    public required int VramMb { get; init; }
    public required int RamMb { get; init; }
    public required Brush VramBadgeBg { get; init; }
    public required Brush VramBadgeFg { get; init; }

    public string CountBadge => Count > 1 ? $"×{Count}" : "";
    public string VramText => $"显存 {VramMb} MB";
    public string RamText => $"{RamMb} MB";
    public Visibility VramVis => VramMb > 0 ? Visibility.Visible : Visibility.Collapsed;
}

public sealed class RightItemVm
{
    public required string Name { get; init; }
    public required string StatusText { get; init; }
    public required Brush StatusBg { get; init; }
    public required Brush StatusFg { get; init; }
}

public partial class MainWindow : Window
{
    private readonly PortalEngine _engine;
    private readonly Action _exitApp;
    private readonly DispatcherTimer _procTimer;

    private List<ProcessEntry> _latestProcesses = new();
    private TelemetryFrame? _lastFrame;
    private string _lastLeftSig = "";
    private string _lastRightSig = "";
    private bool _rightTabDaily;
    private bool _suppressConfigEvents = true;
    private bool _isRefreshingProcs;

    public MainWindow(PortalEngine engine, Action exitApp)
    {
        InitializeComponent();
        _engine = engine;
        _exitApp = exitApp;

        Icon = NativeWindowHelper.CreateWindowIconSource();

        SourceInitialized += (_, _) => ThemeManager.Apply(_engine.Config.Theme, this);
        Loaded += OnLoaded;
        Closing += OnWindowClosing;
        SizeChanged += (_, _) =>
        {
            if (_lastFrame.HasValue) UpdateProgressBars(_lastFrame.Value);
        };

        _procTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _procTimer.Tick += async (_, _) => await RefreshProcessesAsync();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        LoadConfigIntoControls();
        UpdateRightTabVisuals();

        if (NativeMemoryCleaner.IsElevated())
        {
            BtnElevate.Visibility = Visibility.Collapsed;
            TxtSubtitle.Text = "管理员模式 · 内核深度清理免弹窗 · 0 MB 显存";
        }
        else
        {
            TxtSubtitle.Text = "直连 NVML / D3DKMT · 内置内核内存清理 · 0 MB 显存";
        }

        _engine.TelemetryUpdated += OnTelemetryUpdated;
        _engine.StatusNotification += OnStatusNotification;

        ApplyTelemetry(_engine.SampleNow());
        _ = SyncAutoStartStateAsync();
        await RefreshProcessesAsync();
        _procTimer.Start();

        _ = Task.Run(async () =>
        {
            await Task.Delay(1200);
            ProcessThrottler.TrimSelfWorkingSet();
        });
    }

    private void OnWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Never call Close() re-entrantly here; App.OnMainWindowClosed handles staying in tray cleanly.
        _procTimer.Stop();
        _engine.TelemetryUpdated -= OnTelemetryUpdated;
        _engine.StatusNotification -= OnStatusNotification;
    }

    private void LoadConfigIntoControls()
    {
        _suppressConfigEvents = true;
        try
        {
            CmbTheme.ItemsSource = ThemeManager.Themes;
            CmbTheme.SelectedValue = ThemeManager.NormalizeKey(_engine.Config.Theme);

            var plans = PowerPlanService.GetAllPlans();
            var names = plans.Select(p => p.Name).ToList();
            CmbGamePlan.ItemsSource = names;
            CmbNormalPlan.ItemsSource = names;

            CmbGamePlan.SelectedItem = names.FirstOrDefault(n =>
                string.Equals(n, _engine.Config.GamePlanName, StringComparison.OrdinalIgnoreCase)) ?? names.FirstOrDefault();

            CmbNormalPlan.SelectedItem = names.FirstOrDefault(n =>
                string.Equals(n, _engine.Config.NormalPlanName, StringComparison.OrdinalIgnoreCase)) ?? names.FirstOrDefault();

            ChkCleanManual.IsChecked = _engine.Config.CleanMemoryOnManual;
            ChkAutoDetect.IsChecked = _engine.Config.AutoDetectEnabled;
            SyncAutoLabels();
        }
        finally
        {
            _suppressConfigEvents = false;
        }
    }

    private void CmbTheme_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressConfigEvents) return;
        if (CmbTheme.SelectedValue is not string key) return;

        _engine.Config.Theme = key;
        _engine.Config.Save();
        ThemeManager.Apply(key, this);

        // Force live rebind of theme-tinted badges & rows
        UpdateRightTabVisuals();
        _lastLeftSig = "";
        _lastRightSig = "";
        RenderShuttleLists();
        if (_lastFrame.HasValue) ApplyTelemetry(_lastFrame.Value);

        var display = ThemeManager.Themes.FirstOrDefault(t => t.Key == key)?.DisplayName ?? key;
        ShowToast($"已切换主题：{display}", isPositive: true);
    }

    private void SyncAutoLabels()
    {
        TxtEnterW.Text = $"{_engine.Config.EnterWatts} W";
        TxtEnterS.Text = $"{_engine.Config.EnterSeconds} s";
        TxtExitW.Text = $"{_engine.Config.ExitWatts} W";
        TxtExitHint.Text = $"持续 {_engine.Config.ExitSeconds}s 恢复";
    }

    private void ConfigControl_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressConfigEvents) return;

        if (CmbGamePlan.SelectedItem is string gp) _engine.Config.GamePlanName = gp;
        if (CmbNormalPlan.SelectedItem is string np) _engine.Config.NormalPlanName = np;
        _engine.Config.CleanMemoryOnManual = ChkCleanManual.IsChecked == true;
        _engine.Config.AutoDetectEnabled = ChkAutoDetect.IsChecked == true;
        _engine.Config.Save();
        ShowToast("偏好已自动保存", isPositive: true);
    }

    private async Task SyncAutoStartStateAsync()
    {
        var st = await Task.Run(AutoStartService.GetStatus);
        _suppressConfigEvents = true;
        try
        {
            ChkAutoStart.IsChecked = st.Enabled;
            UpdateAutoStartTooltip(st.Enabled, st.IsElevatedTask);
        }
        finally
        {
            _suppressConfigEvents = false;
        }
    }

    private void UpdateAutoStartTooltip(bool enabled, bool isElevatedTask)
    {
        ChkAutoStart.ToolTip = enabled
            ? (isElevatedTask
                ? "当前已开启：管理员静默开机自启（计划任务免 UAC，启动直入托盘 0 MB 显存）"
                : "当前已开启：普通权限静默开机自启（启动直入托盘 0 MB 显存；切至管理员模式重开可免 UAC）")
            : "随 Windows 开机静默启动至托盘后台（0 MB 显存，自动生效日常压制；管理员模式下开启可免 UAC 弹窗）";
    }

    private async void ChkAutoStart_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressConfigEvents) return;
        bool wantEnable = ChkAutoStart.IsChecked == true;
        ChkAutoStart.IsEnabled = false;
        try
        {
            var res = await Task.Run(() => AutoStartService.SetEnabled(wantEnable));
            _suppressConfigEvents = true;
            try
            {
                ChkAutoStart.IsChecked = res.Enabled;
                UpdateAutoStartTooltip(res.Enabled, res.IsElevatedTask);
            }
            finally
            {
                _suppressConfigEvents = false;
            }
            ShowToast(res.Message, isPositive: res.Ok);
        }
        finally
        {
            ChkAutoStart.IsEnabled = true;
        }
    }

    private void OnTelemetryUpdated(TelemetryFrame frame)
    {
        Dispatcher.BeginInvoke(() => ApplyTelemetry(frame));
    }

    private void OnStatusNotification(string msg, bool isSuccess)
    {
        Dispatcher.BeginInvoke(() =>
        {
            ShowToast(msg, isSuccess);
            _ = RefreshProcessesAsync();
        });
    }

    private void ApplyTelemetry(TelemetryFrame f)
    {
        _lastFrame = f;

        if (f.InGameMode)
        {
            ModeBadge.Background = ThemeManager.GetBrush("BadgeGameBg");
            ModeDot.Fill = ThemeManager.GetBrush("AccentGreen");
            ModeBadgeText.Text = $"游戏模式 · {f.ModeReason}";
            BtnToggleMode.Content = "恢复日常模式";
            BtnToggleMode.Background = ThemeManager.GetBrush("BtnRestoreBg");
            BtnToggleMode.Foreground = ThemeManager.GetBrush("TextPrimary");
        }
        else
        {
            ModeBadge.Background = ThemeManager.GetBrush("BadgeNormBg");
            ModeDot.Fill = ThemeManager.GetBrush("TextSecondary");
            ModeBadgeText.Text = "日常模式";
            BtnToggleMode.Content = "开启游戏模式";
            BtnToggleMode.Background = ThemeManager.GetBrush("AccentGreen");
            BtnToggleMode.Foreground = ThemeManager.GetBrush("PrimaryBtnFg");
        }

        if (f.Gpu.Available)
        {
            TxtGpuName.Text = $"{f.Gpu.Name} 显存";
            TxtVramMain.Text = $"{f.Gpu.UsedMb:N0} / {f.Gpu.TotalMb:N0} MiB";
            TxtVramFree.Text = $"剩 {f.Gpu.FreeMb:N0} MiB";
            var vramColor = f.Gpu.FreeMb < 1500
                ? ThemeManager.GetBrush("AccentRed")
                : f.Gpu.FreeMb < 5000
                    ? ThemeManager.GetBrush("AccentAmber")
                    : ThemeManager.GetBrush("AccentGreen");
            TxtVramFree.Foreground = vramColor;
            BarVram.Background = vramColor;

            TxtGpuWatts.Text = $"{f.Gpu.Watts:F1} W";
            TxtGpuUtilTemp.Text = $"{f.Gpu.UtilPercent}% · {f.Gpu.TempC}°C";
        }
        else
        {
            TxtGpuName.Text = "GPU 显存";
            TxtVramMain.Text = "NVML 不可用";
            TxtVramFree.Text = "--";
            TxtGpuWatts.Text = "-- W";
        }

        TxtAutoStatus.Text = f.AutoStatusText;
        TxtActivePlan.Text = $"当前：{f.ActivePowerPlan}";

        TxtRamMain.Text = $"{f.Ram.UsedGb:F1} / {f.Ram.TotalGb:F1} GB";
        TxtRamFree.Text = $"可用 {f.Ram.FreeGb:F1} GB";

        TxtThrottledSummary.Text = $"已压制 {f.ThrottledCount} 个实例";
        UpdateProgressBars(f);
    }

    private void UpdateProgressBars(TelemetryFrame f)
    {
        if (f.Gpu.Available && BarVram.Parent is FrameworkElement vParent && vParent.ActualWidth > 0)
        {
            double vramPct = f.Gpu.TotalMb > 0 ? Math.Clamp((double)f.Gpu.UsedMb / f.Gpu.TotalMb, 0, 1) : 0;
            BarVram.Width = vParent.ActualWidth * vramPct;
        }
        if (f.Gpu.Available && BarWatts.Parent is FrameworkElement wParent && wParent.ActualWidth > 0)
        {
            double wattsPct = Math.Clamp(f.Gpu.Watts / 100.0, 0, 1);
            BarWatts.Width = wParent.ActualWidth * wattsPct;
            BarWatts.Background = f.Gpu.Watts >= _engine.Config.EnterWatts
                ? ThemeManager.GetBrush("AccentGreen")
                : f.Gpu.Watts >= 22
                    ? ThemeManager.GetBrush("AccentAmber")
                    : ThemeManager.GetBrush("AccentBlue");
        }
        if (BarRam.Parent is FrameworkElement rParent && rParent.ActualWidth > 0)
        {
            double ramPct = Math.Clamp(f.Ram.UsedPercent / 100.0, 0, 1);
            BarRam.Width = rParent.ActualWidth * ramPct;
        }
    }

    private async Task RefreshProcessesAsync()
    {
        if (_isRefreshingProcs) return;
        _isRefreshingProcs = true;
        try
        {
            var list = await Task.Run(() => _engine.SampleProcesses());
            _latestProcesses = list;
            RenderShuttleLists();
        }
        catch { }
        finally
        {
            _isRefreshingProcs = false;
        }
    }

    private void RenderShuttleLists()
    {
        string? prevLeft = (LbLeft.SelectedItem as LeftItemVm)?.Name;
        string? prevRight = (LbRight.SelectedItem as RightItemVm)?.Name;
        string filter = TxtSearch.Text.Trim();

        var allListedSet = new HashSet<string>(_engine.Config.ThrottleList, StringComparer.OrdinalIgnoreCase);
        foreach (var d in _engine.Config.DailyThrottleList) allListedSet.Add(d);

        var vHighBg = ThemeManager.GetBrush("VramHighBg");
        var vHighFg = ThemeManager.GetBrush("VramHighFg");
        var vLowBg = ThemeManager.GetBrush("VramLowBg");
        var vLowFg = ThemeManager.GetBrush("VramLowFg");

        var leftItems = _latestProcesses
            .Where(p => !allListedSet.Contains(p.Name))
            .Where(p => string.IsNullOrEmpty(filter) || p.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .Select(p => new LeftItemVm
            {
                Name = p.Name,
                Count = p.InstanceCount,
                VramMb = p.VramMb,
                RamMb = p.RamMb,
                VramBadgeBg = p.VramMb >= 250 ? vHighBg : vLowBg,
                VramBadgeFg = p.VramMb >= 250 ? vHighFg : vLowFg
            })
            .ToList();

        string leftSig = $"{_engine.Config.Theme}#" + string.Join('|', leftItems.Select(x => $"{x.Name}:{x.Count}:{x.VramMb}:{x.RamMb / 4}"));
        if (leftSig != _lastLeftSig)
        {
            _lastLeftSig = leftSig;
            LbLeft.ItemsSource = leftItems;
            TxtLeftCount.Text = leftItems.Count.ToString();
            if (prevLeft != null)
                LbLeft.SelectedItem = leftItems.FirstOrDefault(x => x.Name == prevLeft);
        }

        TxtGameCount.Text = $" {_engine.Config.ThrottleList.Count}";
        TxtDailyCount.Text = $" {_engine.Config.DailyThrottleList.Count}";

        var activeList = _rightTabDaily ? _engine.Config.DailyThrottleList : _engine.Config.ThrottleList;
        var procLookup = _latestProcesses.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
        var rightItems = new List<RightItemVm>();

        var badgeGameBg = ThemeManager.GetBrush("BadgeGameBg");
        var accentGreen = ThemeManager.GetBrush("AccentGreen");
        var rightRunBg = ThemeManager.GetBrush("RightRunBg");
        var rightRunFg = ThemeManager.GetBrush("RightRunFg");
        var rightOffBg = ThemeManager.GetBrush("RightOffBg");
        var textMuted = ThemeManager.GetBrush("TextMuted");

        foreach (var name in activeList)
        {
            int count = 0;
            bool throttled = false;
            if (procLookup.TryGetValue(name, out var entry))
            {
                count = entry.InstanceCount;
                throttled = entry.IsThrottled;
            }
            else
            {
                var live = Process.GetProcessesByName(name);
                count = live.Length;
                foreach (var p in live) p.Dispose();
            }

            if (throttled && count > 0)
            {
                rightItems.Add(new RightItemVm
                {
                    Name = name,
                    StatusText = _rightTabDaily ? $"● 日常压制中 ×{count}" : $"● 已压制 ×{count}",
                    StatusBg = _rightTabDaily ? rightRunBg : badgeGameBg,
                    StatusFg = _rightTabDaily ? rightRunFg : accentGreen
                });
            }
            else if (count > 0)
            {
                rightItems.Add(new RightItemVm
                {
                    Name = name,
                    StatusText = $"● 运行中 ×{count}",
                    StatusBg = rightRunBg,
                    StatusFg = rightRunFg
                });
            }
            else
            {
                rightItems.Add(new RightItemVm
                {
                    Name = name,
                    StatusText = "○ 未运行",
                    StatusBg = rightOffBg,
                    StatusFg = textMuted
                });
            }
        }

        string rightSig = $"{_engine.Config.Theme}#{_rightTabDaily}#" + string.Join('|', rightItems.Select(x => $"{x.Name}:{x.StatusText}"));
        if (rightSig != _lastRightSig)
        {
            _lastRightSig = rightSig;
            LbRight.ItemsSource = rightItems;
            if (prevRight != null)
                LbRight.SelectedItem = rightItems.FirstOrDefault(x => x.Name == prevRight);
        }
    }

    private void ShowToast(string msg, bool isPositive)
    {
        TxtToast.Text = msg;
        TxtToast.Foreground = isPositive
            ? ThemeManager.GetBrush("AccentGreen")
            : ThemeManager.GetBrush("AccentAmber");
    }

    // ---- Primary Actions ----
    private async void BtnToggleMode_Click(object sender, RoutedEventArgs e)
    {
        BtnToggleMode.IsEnabled = false;
        try
        {
            string msg = await Task.Run(() => _engine.InGameMode
                ? _engine.ExitGameMode("手动")
                : _engine.EnterGameMode("手动", allowCleanMem: true));
            ShowToast(msg, isPositive: _engine.InGameMode);
            ApplyTelemetry(_engine.SampleNow());
            await RefreshProcessesAsync();
        }
        finally
        {
            BtnToggleMode.IsEnabled = true;
        }
    }

    private async void BtnCleanMem_Click(object sender, RoutedEventArgs e)
    {
        BtnCleanMem.IsEnabled = false;
        BtnCleanMem.Content = "清理中...";
        try
        {
            var res = await Task.Run(() => _engine.CleanMemoryOnce(allowElevate: true));
            ShowToast(res.Summary, isPositive: true);
            ApplyTelemetry(_engine.SampleNow());
            await RefreshProcessesAsync();
        }
        finally
        {
            BtnCleanMem.Content = "深度清理内存";
            BtnCleanMem.IsEnabled = true;
        }
    }

    private void BtnElevate_Click(object sender, RoutedEventArgs e)
    {
        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(exePath)) return;
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "--elevate-handoff",
                UseShellExecute = true,
                Verb = "runas"
            });
            _exitApp();
        }
        catch
        {
            ShowToast("已取消管理员提权", isPositive: false);
        }
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        ApplyTelemetry(_engine.SampleNow());
        await RefreshProcessesAsync();
        ShowToast("已刷新显存与进程列表", isPositive: true);
    }

    // ---- Stepper Controls ----
    private void EnterW_Minus(object s, RoutedEventArgs e) { _engine.Config.EnterWatts = Math.Max(15, _engine.Config.EnterWatts - 5); SaveAutoParams(); }
    private void EnterW_Plus(object s, RoutedEventArgs e)  { _engine.Config.EnterWatts = Math.Min(200, _engine.Config.EnterWatts + 5); SaveAutoParams(); }
    private void EnterS_Minus(object s, RoutedEventArgs e) { _engine.Config.EnterSeconds = Math.Max(3, _engine.Config.EnterSeconds - 2); SaveAutoParams(); }
    private void EnterS_Plus(object s, RoutedEventArgs e)  { _engine.Config.EnterSeconds = Math.Min(120, _engine.Config.EnterSeconds + 2); SaveAutoParams(); }
    private void ExitW_Minus(object s, RoutedEventArgs e)  { _engine.Config.ExitWatts = Math.Max(5, _engine.Config.ExitWatts - 5); SaveAutoParams(); }
    private void ExitW_Plus(object s, RoutedEventArgs e)   { _engine.Config.ExitWatts = Math.Min(100, _engine.Config.ExitWatts + 5); SaveAutoParams(); }

    private void SaveAutoParams()
    {
        if (_engine.Config.ExitWatts >= _engine.Config.EnterWatts)
            _engine.Config.ExitWatts = Math.Max(5, _engine.Config.EnterWatts - 5);
        SyncAutoLabels();
        _engine.Config.Save();
    }

    private void UpdateRightTabVisuals()
    {
        if (_rightTabDaily)
        {
            BtnTabGame.Background = Brushes.Transparent;
            TxtTabGame.Foreground = ThemeManager.GetBrush("TextSecondary");
            BtnTabDaily.Background = ThemeManager.GetBrush("RightRunBg");
            TxtTabDaily.Foreground = ThemeManager.GetBrush("TextPrimary");
            TxtRightDesc.Text = "常驻压制：只要门户运行即始终保持低优先级 + 效率模式（退出游戏不解除）";
            TxtLeftHint.Text = "右键 / 双击 → 日常压制";
        }
        else
        {
            BtnTabGame.Background = ThemeManager.GetBrush("BadgeGameBg");
            TxtTabGame.Foreground = ThemeManager.GetBrush("TextPrimary");
            BtnTabDaily.Background = Brushes.Transparent;
            TxtTabDaily.Foreground = ThemeManager.GetBrush("TextSecondary");
            TxtRightDesc.Text = "仅进入游戏模式时压制（低优先级 + Win11 效率模式），恢复日常自动解除";
            TxtLeftHint.Text = "右键 / 双击 → 游戏压制";
        }
    }

    private void BtnTabGame_Click(object sender, RoutedEventArgs e)
    {
        if (!_rightTabDaily) return;
        _rightTabDaily = false;
        UpdateRightTabVisuals();
        RenderShuttleLists();
    }

    private void BtnTabDaily_Click(object sender, RoutedEventArgs e)
    {
        if (_rightTabDaily) return;
        _rightTabDaily = true;
        UpdateRightTabVisuals();
        RenderShuttleLists();
    }

    // ---- Shuttle Interactions (Right-Click / Double-Click / Arrow Buttons) ----
    private void MoveLeftToRight(LeftItemVm? item)
    {
        if (item == null) return;
        var msg = _rightTabDaily
            ? _engine.AddToDailyThrottleList(item.Name)
            : _engine.AddToThrottleList(item.Name);
        ShowToast(msg, isPositive: true);
        _lastLeftSig = "";
        _lastRightSig = "";
        RenderShuttleLists();
        ApplyTelemetry(_engine.SampleNow());
    }

    private void MoveRightToLeft(RightItemVm? item)
    {
        if (item == null) return;
        var msg = _rightTabDaily
            ? _engine.RemoveFromDailyThrottleList(item.Name)
            : _engine.RemoveFromThrottleList(item.Name);
        ShowToast(msg, isPositive: false);
        _lastLeftSig = "";
        _lastRightSig = "";
        RenderShuttleLists();
        ApplyTelemetry(_engine.SampleNow());
    }

    private void BtnMoveRight_Click(object sender, RoutedEventArgs e) =>
        MoveLeftToRight(LbLeft.SelectedItem as LeftItemVm);

    private void BtnMoveLeft_Click(object sender, RoutedEventArgs e) =>
        MoveRightToLeft(LbRight.SelectedItem as RightItemVm);

    private void LbLeft_DoubleClick(object sender, MouseButtonEventArgs e) =>
        MoveLeftToRight(LbLeft.SelectedItem as LeftItemVm);

    private void LbRight_DoubleClick(object sender, MouseButtonEventArgs e) =>
        MoveRightToLeft(LbRight.SelectedItem as RightItemVm);

    private void LbLeft_RightClick(object sender, MouseButtonEventArgs e)
    {
        var item = FindVisualItem<LeftItemVm>(e.OriginalSource as DependencyObject);
        if (item != null)
        {
            e.Handled = true;
            MoveLeftToRight(item);
        }
    }

    private void LbRight_RightClick(object sender, MouseButtonEventArgs e)
    {
        var item = FindVisualItem<RightItemVm>(e.OriginalSource as DependencyObject);
        if (item != null)
        {
            e.Handled = true;
            MoveRightToLeft(item);
        }
    }

    private static T? FindVisualItem<T>(DependencyObject? dep) where T : class
    {
        while (dep != null)
        {
            if (dep is ListBoxItem lbi && lbi.DataContext is T vm) return vm;
            dep = VisualTreeHelper.GetParent(dep);
        }
        return null;
    }

    private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e) => RenderShuttleLists();

    private async void BtnKillLeft_Click(object sender, RoutedEventArgs e)
    {
        if (LbLeft.SelectedItem is not LeftItemVm item)
        {
            ShowToast("请先在左栏点选一个进程", isPositive: false);
            return;
        }

        string detail = item.VramMb > 0 ? $"\n预计释放独显显存约 {item.VramMb} MB。" : "";
        var res = MessageBox.Show(
            $"确定要关闭所有 [{item.Name}] 进程（共 {item.Count} 个实例）吗？{detail}",
            "确认关闭进程",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (res != MessageBoxResult.Yes) return;

        var (ok, msg) = _engine.KillProcess(item.Name);
        ShowToast(msg, isPositive: ok);
        await Task.Delay(300);
        ApplyTelemetry(_engine.SampleNow());
        await RefreshProcessesAsync();
    }
}
