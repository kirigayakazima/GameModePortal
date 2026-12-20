# GameModePortal（通用游戏模式门户）

一个轻量、零依赖、原生 Windows 11 深色 UI 的通用游戏辅助与后台压制工具。  
单文件体积约 **240 KB**（依赖系统 `.NET 8 WindowsDesktop` 运行时），开窗显存占用 **0 MB**，托盘后台接近 **0% CPU**。

## 核心特性

- **极致轻量与性能（零子进程轮询）**
  - **GPU 遥测**：进程内直连 `nvml.dll` 读取显卡显存、功耗、温度与负载（不拉起 `nvidia-smi.exe`）
  - **全机进程显存/内存扫描**：单次 `NtQuerySystemInformation(5)` 读取 `WorkingSetPrivateSize`（与任务管理器专用工作集 1:1 一致，无共享 DLL 重复统计）+ 内核 `D3DKMTQueryStatistics(Type=9)` 独立显存，彻底抛弃高开销的 WMI / PDH
  - **电源方案切换**：直连 `powrprof.dll`，即时切换系统全部电源方案（不拉起 `powercfg.exe`）
  - **0 MB 显存占用与静默开机自启**：强制软件光栅渲染 + 纯 Win32 `Shell_NotifyIconW` 托盘，支持一键开启静默托盘开机自启（`--tray`，管理员模式下自动注册免 UAC 计划任务）；点击右上角 `×` 销毁主窗口并退至托盘后台（仅右键托盘图标「彻底退出」才关闭程序）
- **双模式进程压制（左右穿梭框）**
  - **游戏压制名单**：仅进入游戏模式时施加 `BelowNormal` 优先级 + Windows 11 效率模式（`EcoQoS`），退出游戏模式自动恢复
  - **日常压制名单**：只要门户运行（含托盘后台）即持续保持压制，定期捕获新生成的子进程并补压，退出游戏模式不解除
  - **直觉操作**：左栏支持实时搜索与系统关键进程保护，左右框均支持 **右键 / 双击 / 中间箭头** 秒速移动，所有偏好自动实时保存到 `config.json`
- **多套原生风格主题（即时切换）**
  - 内置 5 套精选配色：**曜石深黑（Obsidian）**、**晨光浅白（Daylight）**、**极光深蓝（Nord）**、**赛博霓虹（Cyber）**、**暖沙护眼（Paper）**
  - 联动 Windows 11 原生标题栏深浅色与边框色（`DwmSetWindowAttribute`），工具提示、下拉菜单与滚动条全套自适应
- **内置内核级深度内存清理（原生替代 Mem Reduct）**
  - 直接调用 `NtSetSystemInformation`（`SystemFileCacheInformation` + `SystemMemoryListInformation` 清空工作集、修改页、普通及低优先级备用列表）
  - 普通权限运行时按需拉起一次性无窗口提权助手（`--clean-only`），也可一键切换管理员模式免 UAC 弹窗
- **智能显卡功耗自动切换**
  - 支持自定义进入/退出阈值与防抖时长（默认 `> 35W` 持续 `10s` 进入游戏模式、`< 20W` 持续 `60s` 恢复日常模式）
  - 自动触发时默认跳过内存清理，防止游戏加载期发生瞬时卡顿

## 环境要求

- Windows 10 / Windows 11 (x64，推荐 Windows 11 以获得深色标题栏圆角与完整 `EcoQoS` 支持)
- [.NET 8.0 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/8.0)
- NVIDIA 显卡驱动（提供 `nvml.dll`；非 N 卡环境下其余内存/电源/压制功能仍可正常工作）

## 编译打包

```powershell
dotnet publish GameModePortal.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o ./publish
```

## 项目结构

```text
GameModeApp/
├── Assets/
│   └── app.ico                 # 多分辨率原生 Fluent 矢量图标（16~256px）
├── Core/
│   ├── AppConfig.cs            # JSON 配置读写与互斥校验
│   ├── AutoStartService.cs     # 静默托盘开机自启（管理员免 UAC 计划任务 / HKCU Run）
│   ├── NvmlMonitor.cs          # nvml.dll 进程内 GPU 遥测
│   ├── PdhVramMonitor.cs       # NtQuerySystemInformation(WorkingSetPrivateSize) + D3DKMT 扫描
│   ├── PowerPlanService.cs     # powrprof.dll 电源方案枚举与切换
│   ├── ProcessThrottler.cs     # BelowNormal + Win11 EcoQoS 压制与恢复
│   ├── NativeMemoryCleaner.cs  # Windows NT 内核级内存清理
│   └── PortalEngine.cs         # 心跳调度、功耗回差状态机与名单管理
├── NativeWindowHelper.cs       # Win11 DWM 主题标题栏/圆角 + 纯矢量托盘图标生成
├── ThemeManager.cs             # 5 套深浅主题动态配色引擎（DynamicResource + DWM 联动）
├── Win32TrayIcon.cs            # 纯 Win32 Shell_NotifyIconW 托盘宿主
├── App.xaml / App.xaml.cs      # 单实例控制、--tray / --clean-only 入口、托盘生命周期
└── MainWindow.xaml / .cs       # Win11 Fluent 响应式双栏 UI
```

## License

[MIT](LICENSE)
