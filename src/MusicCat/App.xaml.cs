using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace MusicCat;

/// <summary>
/// Music Cat 的独立外壳：一个托盘图标、一个挂件窗口、一个设置窗口。
/// 不读取、不启动、不引用 Frame HUD 的任何东西。
/// </summary>
public partial class App : Application
{
    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

    private static readonly IntPtr PerMonitorV2 = new(-4);

    public static CatSettings Settings { get; private set; } = new();

    private static WinForms.NotifyIcon? _tray;
    private static WinForms.ToolStripMenuItem? _showItem;
    private static WinForms.ToolStripMenuItem? _lockItem;
    private static WinForms.ToolStripMenuItem? _autoItem;
    private static Mutex? _mutex;
    private static EventWaitHandle? _signal;

    private DispatcherTimer? _themeTimer;

    protected override void OnStartup(StartupEventArgs e)
    {
        _mutex = new Mutex(true, "MusicCat.SingleInstance", out bool created);
        if (!created)
        {
            try
            {
                using EventWaitHandle handle = EventWaitHandle.OpenExisting("MusicCat.ShowWidget");
                handle.Set();
            }
            catch
            {
            }
            Shutdown();
            Environment.Exit(0);
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            CrashLogger.Write(args.Exception, "DispatcherUnhandledException");
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            CrashLogger.Write(args.ExceptionObject as Exception, "AppDomain.UnhandledException");

        base.OnStartup(e);

        ThemeManager.Refresh();
        Settings = CatSettingsStore.Load();
        SiteConfig.LoadLocal();
        AutostartService.SyncFromRegistry();

        CreateTray();
        StartSignalListener();
        StartThemeTimer();

        bool shotOnly = e.Args.Length > 0 && e.Args[0] == "--settings-shot";
        bool firstRun = !CatSettingsStore.Exists;
        if (!shotOnly && (firstRun || Settings.Enabled))
        {
            ShowWidget();
            DjWindow.RestoreMirrors();
        }

        if (e.Args.Length > 0 && e.Args[0] == "--changelog")
        {
            ChangelogWindow.ShowOrFocus();
            var ct = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2200) };
            ct.Tick += (_, _) =>
            {
                ct.Stop();
                try
                {
                    System.IO.File.WriteAllText(@"D:\FrameLab\_shots\changelog_ok.txt",
                        "alive=" + (ChangelogWindow.Current != null));
                }
                catch { }
                Shutdown();
            };
            ct.Start();
            return;
        }

        if (e.Args.Length > 0 && e.Args[0] == "--check-update")
        {
            _ = System.Threading.Tasks.Task.Run(async () =>
            {
                string txt = await UpdateService.DiagnoseAsync();
                try
                {
                    System.IO.File.WriteAllText(@"D:\FrameLab\_shots\update_check.txt", txt);
                }
                catch { }
                Dispatcher.Invoke(() => Shutdown());
            });
            return;
        }

        if (Array.IndexOf(e.Args, "--settings") >= 0) OpenSettings();

        if (shotOnly)
        {
            OpenSettings();
            _ = System.Threading.Tasks.Task.Run(async () =>
            {
                await System.Threading.Tasks.Task.Delay(1600);
                Dispatcher.Invoke(() =>
                {
                    try
                    {
                        int page = 3;
                        if (e.Args.Length > 1 && int.TryParse(e.Args[1], out int p)) page = p;
                        SettingsWindow.Current?.SelectPage(page);
                        SettingsWindow.Current?.UpdateLayout();
                        SettingsWindow.Current?.SaveSnapshot(@"D:\FrameLab\_shots\settings.png");
                    }
                    catch { }
                    Shutdown();
                });
            });
        }

        if (e.Args.Length > 0 && e.Args[0] == "--shot")
        {
            _ = System.Threading.Tasks.Task.Run(async () =>
            {
                await System.Threading.Tasks.Task.Delay(1800);
                Dispatcher.Invoke(() =>
                {
                    try
                    {
                        System.IO.File.WriteAllText(@"D:\FrameLab\_shots\shot_enter.txt",
                            "cur=" + (DjWindow.Current != null));
                        DjWindow.Current?.SaveSnapshot(@"D:\FrameLab\_shots\render.png");
                    }
                    catch (Exception ex)
                    {
                        try { System.IO.File.WriteAllText(@"D:\FrameLab\_shots\shot_err.txt", ex.ToString()); } catch { }
                    }
                    Shutdown();
                });
            });
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _tray?.Dispose(); } catch { }
        try { _signal?.Dispose(); } catch { }
        try { _mutex?.ReleaseMutex(); } catch { }
        try { _mutex?.Dispose(); } catch { }
        base.OnExit(e);
    }

    // ---------- 挂件控制 ----------

    public static void ShowWidget()
    {
        Settings.Enabled = true;
        CatSettingsStore.Save(Settings);
        DjWindow.ShowOrFocus();
        if (DjWindow.MirrorCount != Settings.Mirrors.Count) DjWindow.RestoreMirrors();
        UpdateMenu();
    }

    public static void HideWidget()
    {
        Settings.Enabled = false;
        CatSettingsStore.Save(Settings);
        DjWindow.CloseAllMirrors();
        DjWindow.Current?.Hide();
        UpdateMenu();
    }

    /// <summary>打开独立的设置窗口，和挂件是两个互不嵌套的窗口。</summary>
    public static void OpenSettings()
    {
        SettingsWindow.ShowOrFocus();
    }

    public static void ToggleLock()
    {
        Settings.Locked = !Settings.Locked;
        CatSettingsStore.Save(Settings);
        DjWindow.Current?.ApplySettings();
        SettingsWindow.Current?.Sync();
        UpdateMenu();
    }

    public static void ToggleAutostart()
    {
        bool next = !AutostartService.IsEnabled();
        if (AutostartService.SetEnabled(next)) UpdateMenu();
        SettingsWindow.Current?.Sync();
    }

    public static void ExitApp()
    {
        SettingsWindow.CloseCurrent();
        DjWindow.Shutdown();
        try { _tray?.Dispose(); } catch { }
        Current.Shutdown();
    }

    // ---------- 托盘 ----------

    private static void CreateTray()
    {
        _tray = new WinForms.NotifyIcon
        {
            Text = "Music Cat · 桌面打碟猫",
            Visible = true
        };

        try
        {
            string ico = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
            _tray.Icon = File.Exists(ico)
                ? new Drawing.Icon(ico)
                : Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        }
        catch
        {
        }

        _showItem = new WinForms.ToolStripMenuItem("显示 Music Cat");
        _showItem.Click += (_, _) => ShowWidget();

        var hide = new WinForms.ToolStripMenuItem("隐藏 Music Cat");
        hide.Click += (_, _) => HideWidget();

        var settings = new WinForms.ToolStripMenuItem("打开设置");
        settings.Click += (_, _) => OpenSettings();

        _lockItem = new WinForms.ToolStripMenuItem("锁定位置");
        _lockItem.Click += (_, _) => ToggleLock();

        _autoItem = new WinForms.ToolStripMenuItem("开机自启");
        _autoItem.Click += (_, _) => ToggleAutostart();

        var cfg = new WinForms.ToolStripMenuItem("打开配置文件夹");
        cfg.Click += (_, _) =>
        {
            try { System.Diagnostics.Process.Start("explorer.exe", CatSettingsStore.Directory); } catch { }
        };

        var quit = new WinForms.ToolStripMenuItem("退出");
        quit.Click += (_, _) => ExitApp();

        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add(_showItem);
        menu.Items.Add(hide);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(settings);
        menu.Items.Add(_lockItem);
        menu.Items.Add(_autoItem);
        menu.Items.Add(cfg);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(quit);

        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowWidget();

        UpdateMenu();
    }

    private static void UpdateMenu()
    {
        if (_tray == null) return;

        bool visible = DjWindow.Current is { IsVisible: true } && Settings.Enabled;
        if (_showItem != null) _showItem.Text = visible ? "Music Cat 已在桌面" : "显示 Music Cat";
        if (_lockItem != null) _lockItem.Checked = Settings.Locked;
        if (_autoItem != null) _autoItem.Checked = AutostartService.IsEnabled();

        _tray.Text = visible ? "Music Cat · 运行中" : "Music Cat · 已隐藏";
    }

    // ---------- 单实例唤起 ----------

    private static void StartSignalListener()
    {
        _signal = new EventWaitHandle(false, EventResetMode.AutoReset, "MusicCat.ShowWidget");
        var thread = new Thread(() =>
        {
            while (true)
            {
                try
                {
                    if (!_signal.WaitOne(Timeout.Infinite)) continue;
                }
                catch
                {
                    return;
                }

                Current?.Dispatcher.BeginInvoke(new Action(ShowWidget));
            }
        })
        {
            IsBackground = true,
            Name = "MusicCat.ShowSignal"
        };
        thread.Start();
    }

    // ---------- 主题跟随 ----------

    private void StartThemeTimer()
    {
        _themeTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(3)
        };
        _themeTimer.Tick += (_, _) =>
        {
            ThemeManager.Refresh();
            DjWindow.Current?.ApplySettings();
        };
        _themeTimer.Start();
    }
}