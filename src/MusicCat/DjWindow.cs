using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;
using ShapePath = System.Windows.Shapes.Path;

namespace MusicCat;

/// <summary>
/// 桌面音乐打碟猫挂件。无边框、常驻置顶、不抢焦点。
/// 全部界面代码构建，避免 XAML 里几十个元素反复排版。
/// </summary>
public partial class DjWindow : Window
{
    private const double BaseWidth = 300;
    private const double CatHeight = 220;

    private readonly CatSettings _s;
    private readonly int _mirror;          // -1 = 主挂件，>=0 = 第 n 个镜像
    private readonly BeatEngine _beat;
    private readonly MusicSession _music;
    private readonly DjCatView _cat;

    private Border _root = null!;
    private TextBlock _titleLine = null!;
    private TextBlock _lyricPrev = null!;
    private TextBlock _lyricCur = null!;
    private TextBlock _lyricNext = null!;
    private TextBlock _timeLabel = null!;
    private Grid _track = null!;
    private Border _rail = null!;
    private Border _fill = null!;
    private System.Windows.Shapes.Ellipse _knob = null!;
    private DjIconButton _playBtn = null!;
    private DjIconButton _lyricBtn = null!;
    private FrameworkElement _deskBar = null!;
    private Grid _trackHost = null!;
    private Grid _catHost = null!;
    private StackPanel _controlBar = null!;
    private Border _ctlHost = null!;

    private LyricsDocument _lyrics = LyricsDocument.Empty;
    private string _trackKey = "";
    private int _lyricIndex = -2;
    private double _lyricFade = 1;
    private bool _draggingProgress;
    private bool _closing;

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastTick;
    private DispatcherTimer? _frameTimer;
    private TimeSpan _seekPreview = TimeSpan.MinValue;

    private const int FrameMs = 40;   // 目标 30fps

    // 句柄缓存：构造期绝不能通过 WindowInteropHelper.Handle 逼窗口提前建出来，
    // 那会在 SourceInitialized 里再进一次 ApplyHotkey / ScreenWork，直接栈溢出。
    private IntPtr _hwnd;
    private int _layoutDepth;
    private int _layoutGuardHits;

    private static void BootLog(string msg)
    {
        // 发布版不写盘；保留调用点，需要排查时在此打开。
    }

    public static DjWindow? Current { get; private set; }

    public DjWindow(CatSettings settings, int mirrorIndex = -1)
    {
        _s = settings;
        _mirror = mirrorIndex;
        _beat = new BeatEngine();
        _music = new MusicSession();
        _cat = new DjCatView(_beat);

        BootLog("ctor start mirror=" + mirrorIndex);
        ConfigureWindow();
        BootLog("ConfigureWindow ok");
        BuildUi();
        BootLog("BuildUi ok");
        ApplyScale();
        BootLog("ApplyScale ok");
        ApplyStyle();
        ApplyCollapse();
        _cat.Saver = _s.PowerSaver;

        BootLog("ctor end");
        Loaded += OnLoaded;
        Closed += OnClosed;
        SourceInitialized += (_, _) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            BootLog("SourceInitialized hwnd=" + _hwnd);
            ApplyAcrylic();
            ApplyHotkey();
        };
        SizeChanged += (_, _) => UpdateRegion();
    }

    public static void ShowOrFocus()
    {
        if (Current != null)
        {
            Current.Show();
            Current.Activate();
            Current.Topmost = true;
            return;
        }

        var settings = App.Settings;
        settings.Enabled = true;
        CatSettingsStore.Save(settings);

        BootLog("ShowOrFocus: ctor begin");
        DjWindow win;
        try
        {
            win = new DjWindow(settings);
            BootLog("ShowOrFocus: ctor done");
        }
        catch (Exception ex)
        {
            BootLog("ShowOrFocus: ctor EX " + ex);
            throw;
        }

        int probe = -1;
        if (probe >= 0 && probe <= 2)
        {
                BootLog("probe=" + probe);
        }

        try
        {
            BootLog("before Show");
            win.Show();
            BootLog("after Show vis=" + win.IsVisible);
            IntPtr hh = new WindowInteropHelper(win).Handle;
            BootLog("after Handle=" + hh);
        }
        catch (Exception ex)
        {
            BootLog("ShowOrFocus: Show EX " + ex);
            throw;
        }
        Current = win;
    }

    public static void Shutdown()
    {
        CloseAllMirrors();
        DjWindow? win = Current;
        if (win == null) return;
        win._closing = true;
        win.Close();
        Current = null;
    }

    // ---------- 窗口基础 ----------



    private void ConfigureWindow()
    {
        Title = "Music Cat";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = null;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.Manual;
        WindowStartupLocation = WindowStartupLocation.Manual;
        FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
        UseLayoutRounding = false;
        SnapsToDevicePixels = false;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);

        // 分层窗口不能挂 WindowChrome，拖动交给 DragMove。
    }

    private void ApplyAcrylic()
    {
        // 分层窗口没有底，DWM 毛玻璃无处可涂；质感全部交给自绘层。
    }

    private void BuildUi()
    {
        _root = new Border
        {
            Width = BaseWidth,
            CornerRadius = new CornerRadius(0),
            Background = null,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0, 10, 0, 9)
        };

        var stack = new StackPanel();

        // 1. 打碟猫
        _cat.Width = 300;
        _cat.Height = 220;
        _catHost = new Grid { Height = CatHeight, Margin = new Thickness(0) };
        var catBox = new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
        catBox.Child = _cat;
        _catHost.Children.Add(catBox);
        stack.Children.Add(_catHost);

        // 2. 曲名行
        _titleLine = new TextBlock
        {
            FontSize = 10.5,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(18, 1, 18, 3),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Text = "正在等待音乐…"
        };
        stack.Children.Add(_titleLine);

        // 3. 歌词三行
        var lyricGrid = new Grid { Height = 44, Margin = new Thickness(14, 0, 14, 4) };
        lyricGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(19, GridUnitType.Star) });
        lyricGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30, GridUnitType.Star) });
        lyricGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(19, GridUnitType.Star) });

        _lyricPrev = MakeLyricLine(10.5, 0);
        _lyricCur = MakeLyricLine(14.5, 1);
        _lyricNext = MakeLyricLine(10.5, 2);
        _lyricCur.FontWeight = FontWeights.SemiBold;

        lyricGrid.Children.Add(_lyricPrev);
        lyricGrid.Children.Add(_lyricCur);
        lyricGrid.Children.Add(_lyricNext);
        stack.Children.Add(lyricGrid);

        // 4. 进度条
        _trackHost = new Grid { Height = 16, Margin = new Thickness(20, 0, 20, 0) };
        _trackHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _trackHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });

        _track = new Grid { Height = 16, Background = Brushes.Transparent, Cursor = Cursors.Hand };
        var rail = new Border
        {
            Height = 3.5,
            CornerRadius = new CornerRadius(2),
            VerticalAlignment = VerticalAlignment.Center
        };
        _fill = new Border
        {
            Height = 3.5,
            CornerRadius = new CornerRadius(2),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Width = 0
        };
        _knob = new System.Windows.Shapes.Ellipse
        {
            Width = 8.5,
            Height = 8.5,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(-4, 0, 0, 0)
        };

        _rail = rail;
        _track.Children.Add(rail);
        _track.Children.Add(_fill);
        _track.Children.Add(_knob);
        _track.MouseLeftButtonDown += Track_MouseDown;
        _track.MouseMove += Track_MouseMove;
        _track.MouseLeftButtonUp += Track_MouseUp;
        _trackHost.Children.Add(_track);

        _timeLabel = new TextBlock
        {
            FontSize = 8.5,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
            Opacity = 0.55
        };
        Grid.SetColumn(_timeLabel, 1);
        _trackHost.Children.Add(_timeLabel);
        stack.Children.Add(_trackHost);

        // 5. transport：参考图那种整条黑底播放器（词 / ◀◀ ▶ ▶▶ / 深灰胶囊 + 喇叭）
        var bar = new Grid { Height = 40 };

        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // 左：词
        var lyricChip = new Border
        {
            Width = 32,
            Height = 28,
            CornerRadius = new CornerRadius(9),
            VerticalAlignment = VerticalAlignment.Center,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            Child = new TextBlock
            {
                Text = "词",
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromArgb(0xD0, 0xF3, 0xEF, 0xFF)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        lyricChip.MouseEnter += (_, _) => lyricChip.Background = new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF));
        lyricChip.MouseLeave += (_, _) => lyricChip.Background = Brushes.Transparent;
        lyricChip.MouseLeftButtonUp += (_, e) => { e.Handled = true; ToggleLyrics(); };
        bar.Children.Add(lyricChip);

        // 中：三个播放键
        var mid = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var prevBtn = new DjIconButton(Icons.Prev, 10, false, () => _ = PreviousAsync());
        prevBtn.Width = 28; prevBtn.Height = 28; prevBtn.Margin = new Thickness(6, 0, 6, 0);

        _playBtn = new DjIconButton(Icons.Play, 13, false, () => _ = TogglePlayAsync());
        _playBtn.Width = 34; _playBtn.Height = 30; _playBtn.Margin = new Thickness(2, 0, 2, 0);

        var nextBtn = new DjIconButton(Icons.Next, 10, false, () => _ = NextAsync());
        nextBtn.Width = 28; nextBtn.Height = 28; nextBtn.Margin = new Thickness(6, 0, 6, 0);

        mid.Children.Add(prevBtn);
        mid.Children.Add(_playBtn);
        mid.Children.Add(nextBtn);
        Grid.SetColumn(mid, 1);
        bar.Children.Add(mid);

        // 右：设置 + 深灰胶囊（喇叭）
        var rightGroup = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        var setBtn = new DjIconButton(Icons.Settings, 11, true, () => SettingsWindow.ShowOrFocus());
        setBtn.Width = 26; setBtn.Height = 26; setBtn.Margin = new Thickness(0, 0, 6, 0);
        rightGroup.Children.Add(setBtn);

        var pill = new Border
        {
            Height = 26,
            CornerRadius = new CornerRadius(13),
            Padding = new Thickness(9, 0, 9, 0),
            Background = new SolidColorBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)),
            VerticalAlignment = VerticalAlignment.Center
        };
        var volBtn = new DjIconButton(Icons.Volume, 11, true, () =>
        {
            SettingsWindow.ShowOrFocus();
            SettingsWindow.Current?.SelectPage(2);
        });
        volBtn.Width = 18; volBtn.Height = 22;
        pill.Child = volBtn;
        rightGroup.Children.Add(pill);

        Grid.SetColumn(rightGroup, 2);
        bar.Children.Add(rightGroup);

        _lyricBtn = new DjIconButton(Icons.Lyric, 11, true, () => ToggleLyrics());
        _lyricBtn.Visibility = Visibility.Collapsed;

        _controlBar = mid;   // 保留引用（折叠时要隐藏三键）

        _ctlHost = new Border
        {
            Child = bar,
            CornerRadius = new CornerRadius(13),
            Padding = new Thickness(8, 0, 8, 0),
            Background = new SolidColorBrush(Color.FromArgb(0xE8, 0x09, 0x07, 0x0E)),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x1E, 0xFF, 0xFF, 0xFF))
        };
        stack.Children.Add(_ctlHost);

        // desk keys are intentionally not added: user asked to remove them
        _deskBar = BuildDeskBar();
        _deskBar.Visibility = Visibility.Collapsed;

        var stage = new Grid();
        stage.Children.Add(stack);

        _root.Child = stage;
        BootLog("build level 99 (full)");
        Content = _root;

        // 拖动 / 缩放
        _root.MouseLeftButtonDown += Root_MouseDown;
        _root.MouseRightButtonUp += Root_RightClick;
        _root.PreviewMouseWheel += Root_MouseWheel;

        BuildContextMenu();
    }

    private TextBlock MakeLyricLine(double size, int row)
    {
        var tb = new TextBlock
        {
            FontSize = size,
            TextAlignment = TextAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap,
            Text = row switch
            {
                0 => "",
                1 => "桌面打碟猫已就位",
                _ => ""
            }
        };

        Grid.SetRow(tb, row);
        return tb;
    }

    /// <summary>右下角拖拽缩放手柄：默认完全透明，悬停才露出一点光。</summary>
    private Border BuildGrip()
    {
        var dot = new Border
        {
            Width = 9,
            Height = 9,
            CornerRadius = new CornerRadius(5),
            Background = new SolidColorBrush(Color.FromArgb(0, 0xFF, 0xFF, 0xFF)),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 5, 5)
        };

        var grip = new Border
        {
            Width = 24,
            Height = 24,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = Brushes.Transparent,
            Cursor = Cursors.SizeNWSE,
            Child = dot
        };

        double startX = 0;
        double startScale = 1;
        bool dragging = false;

        grip.MouseEnter += (_, _) =>
        {
            if (!_s.Locked && _s.Collapse != CatCollapse.BarOnly)
                dot.Background = new SolidColorBrush(Color.FromArgb(0x96, 0xA7, 0x8B, 0xFA));
        };
        grip.MouseLeave += (_, _) =>
            dot.Background = new SolidColorBrush(Color.FromArgb(0, 0xFF, 0xFF, 0xFF));

        grip.MouseLeftButtonDown += (_, e) =>
        {
            if (_s.Locked) return;
            dragging = true;
            startX = PointToScreen(e.GetPosition(this)).X;
            startScale = _s.Scale;
            grip.CaptureMouse();
            e.Handled = true;
        };
        grip.MouseMove += (_, e) =>
        {
            if (!dragging) return;
            double dx = PointToScreen(e.GetPosition(this)).X - startX;
            SetScale(startScale + dx / 280.0);
            e.Handled = true;
        };
        grip.MouseLeftButtonUp += (_, e) =>
        {
            if (!dragging) return;
            dragging = false;
            grip.ReleaseMouseCapture();
            CatSettingsStore.Save(_s);
            e.Handled = true;
        };

        return grip;
    }

    private void Root_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_s.Locked) return;
        SetScale(_s.Scale + (e.Delta > 0 ? 0.06 : -0.06));
        e.Handled = true;
    }

    /// <summary>统一的大小入口：滚轮、拖拽、设置滑块都走这里。</summary>
    private void SetScale(double value)
    {
        double next = Math.Round(Math.Clamp(value, 0.7, 2.0), 2);
        if (Math.Abs(next - _s.Scale) < 0.001) return;

        _s.Scale = next;
        ApplyScale();
        SettingsWindow.Current?.Sync();
        CatSettingsStore.Save(_s);
    }
    private FrameworkElement BuildDeskBar()
    {
        var panel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Height = 26,
            Margin = new Thickness(0, 0, 0, 0)
        };

        panel.Children.Add(MiniKey("上一桌面", () => DjKeys.SendDesktop(false)));
        panel.Children.Add(MiniKey("显示桌面", DjKeys.ShowDesktop));
        panel.Children.Add(MiniKey("锁屏", DjKeys.LockScreen));
        return panel;
    }

    private FrameworkElement MiniKey(string text, Action action)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = 9.3,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var bd = new Border
        {
            Child = label,
            Height = 21,
            Padding = new Thickness(8, 0, 8, 0),
            CornerRadius = new CornerRadius(7),
            Margin = new Thickness(3, 0, 3, 0),
            Cursor = Cursors.Hand,
            Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255))
        };

        var scale = new ScaleTransform(1, 1);
        bd.RenderTransform = scale;
        bd.RenderTransformOrigin = new Point(0.5, 0.5);

        bd.MouseEnter += (_, _) => bd.Background = new SolidColorBrush(Color.FromArgb(54, 167, 139, 250));
        bd.MouseLeave += (_, _) => bd.Background = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255));
        bd.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            action();
        };
        bd.MouseLeftButtonDown += (_, e) => e.Handled = true;
        bd.Tag = label;
        _deskKeys.Add(bd);
        return bd;
    }

    private readonly List<Border> _deskKeys = new();

    // ---------- 生命周期 ----------

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (Environment.GetEnvironmentVariable("DJ_LEAN") == "1") return;
        // 启动就自愈一次：不管配置里写的是什么形态，先把整只挂件拉回完整，再摆位置。
        EnsureFullForm();
        PlaceWindow();
        ApplyThemeColors();

        try
        {
            await _music.StartAsync();
        }
        catch
        {
        }

        _music.Changed += OnMusicChanged;
        _music.TrackChanged += OnTrackChanged;

        _beat.SetSensitivity(_s.Sensitivity);
        _beat.Start();

        ThemeManager.Changed += OnSystemThemeChanged;
        _frameTimer ??= new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(FrameMs) };
        _frameTimer.Tick -= OnRendering;
        _frameTimer.Tick += OnRendering;
        _frameTimer.Start();

        RefreshMusicUi();
        _ = ReloadLyricsAsync();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        if (_frameTimer != null)
        {
            _frameTimer.Stop();
            _frameTimer.Tick -= OnRendering;
        }
        ThemeManager.Changed -= OnSystemThemeChanged;
        _music.Changed -= OnMusicChanged;
        _music.TrackChanged -= OnTrackChanged;

        try
        {
            _beat.Stop();
            _beat.Dispose();
        }
        catch
        {
        }

        try
        {
            _music.Dispose();
        }
        catch
        {
        }

        if (_hotkeyRegistered)
        {
            try
            {
                IntPtr h = new WindowInteropHelper(this).Handle;
                if (h != IntPtr.Zero) UnregisterHotKey(h, HotkeyId);
            }
            catch { }
            _hotkeyRegistered = false;
        }

        PersistPosition();
        if (_mirror >= 0) MirrorWindows.Remove(this);
        if (ReferenceEquals(Current, this)) Current = null;
    }

    private void PlaceWindow()
    {
        if (_mirror >= 0)
        {
            MirrorSpot? spot = _mirror < _s.Mirrors.Count ? _s.Mirrors[_mirror] : null;
            if (spot != null && !double.IsNaN(spot.Left) && !double.IsNaN(spot.Top))
            {
                Left = spot.Left;
                Top = spot.Top;
            }
            else
            {
                Rect area = MirrorScreen(_mirror);
                Left = area.Right - Width - 40;
                Top = area.Bottom - Height - 56;
            }
            ClampToScreen();
            return;
        }

        if (!double.IsNaN(_s.Left) && !double.IsNaN(_s.Top))
        {
            Left = _s.Left;
            Top = _s.Top;
            ClampToScreen();
        }
        else
        {
            Rect work = SystemParameters.WorkArea;
            Left = work.Right - Width - 40;
            Top = work.Bottom - Height - 56;
        }
    }

    /// <summary>第 index+1 块屏的工作区，单位 DIP；屏幕不够就回主屏。</summary>
    private Rect MirrorScreen(int index)
    {
        var screens = System.Windows.Forms.Screen.AllScreens;
        if (screens.Length == 0) return SystemParameters.WorkArea;
        var sc = screens[Math.Min(index + 1, screens.Length - 1)];
        double dpi = 1;
        try { dpi = VisualTreeHelper.GetDpi(this).DpiScaleX; } catch { }
        if (dpi <= 0.1) dpi = 1;
        var r = sc.WorkingArea;
        return new Rect(r.Left / dpi, r.Top / dpi, r.Width / dpi, r.Height / dpi);
    }

    private void ClampToScreen()
    {
        if (_layoutDepth > 24) { if (_layoutGuardHits++ < 3) BootLog("ClampToScreen 递归保护 depth=" + _layoutDepth); return; }
        _layoutDepth++;
        try { ClampToScreenCore(); } finally { _layoutDepth--; }
    }

    private void ClampToScreenCore()
    {
        Rect work = ScreenWork();
        double w = Math.Max(Width, 120);
        double h = Math.Max(Height, 60);
        // 以前允许窗口超出屏幕 40%，右侧一块永远看不到；改成完整收在屏幕内
        const double pad = 4;
        Left = Math.Clamp(Left, work.Left + pad, Math.Max(work.Left + pad, work.Right - w - pad));
        Top = Math.Clamp(Top, work.Top + pad, Math.Max(work.Top + pad, work.Bottom - h - pad));
    }

    // ---------- 显示器 ----------

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    /// <summary>窗口当前所在那块屏的工作区（DIP）。多屏时必须按这块屏算，不能再用主屏 WorkArea。</summary>
    private Rect ScreenWork()
    {
        try
        {
            IntPtr h = _hwnd;
            if (h == IntPtr.Zero) return SystemParameters.WorkArea;
            var mi = new MonitorInfo { cbSize = Marshal.SizeOf<MonitorInfo>() };
            IntPtr mon = h == IntPtr.Zero ? IntPtr.Zero : MonitorFromWindow(h, 2);
            if (mon != IntPtr.Zero && GetMonitorInfo(mon, ref mi))
            {
                var src = PresentationSource.FromVisual(this);
                Matrix m = src?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
                Point tl = m.Transform(new Point(mi.rcWork.Left, mi.rcWork.Top));
                Point br = m.Transform(new Point(mi.rcWork.Right, mi.rcWork.Bottom));
                return new Rect(tl, br);
            }
        }
        catch { }
        return SystemParameters.WorkArea;
    }

    // ---------- 全局热键 ----------

    private const int HotkeyId = 0x4D43;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private HwndSource? _hotkeySource;
    private bool _hotkeyRegistered;

    /// <summary>注册 / 重新注册全局置顶热键。镜像窗口不注册，避免多个窗口抢同一个键。</summary>
    public void ApplyHotkey()
    {
        if (_mirror >= 0) return;

        IntPtr h = _hwnd;
        if (h == IntPtr.Zero) return;

        if (_hotkeyRegistered)
        {
            try { UnregisterHotKey(h, HotkeyId); } catch { }
            _hotkeyRegistered = false;
        }

        _hotkeySource ??= HwndSource.FromHwnd(h);
        if (_hotkeySource != null)
        {
            _hotkeySource.RemoveHook(HotkeyHook);
            _hotkeySource.AddHook(HotkeyHook);
        }

        _hotkeyRegistered = RegisterHotKey(h, HotkeyId, _s.HotkeyMod, _s.HotkeyKey);
        if (!_hotkeyRegistered)
            CrashLogger.Write(null, $"hotkey 注册失败 mod={_s.HotkeyMod} key={_s.HotkeyKey}");
    }

    private IntPtr HotkeyHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_HOTKEY = 0x0312;
        if (msg == WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            ToggleTopmost();
        }
        return IntPtr.Zero;
    }

    /// <summary>切换始终置顶，快捷键和右键菜单都走这里。</summary>
    public void ToggleTopmost()
    {
        _s.AlwaysOnTop = !_s.AlwaysOnTop;
        Topmost = _s.AlwaysOnTop;
        foreach (DjWindow w in new List<DjWindow>(MirrorWindows)) w.Topmost = _s.AlwaysOnTop;
        CatSettingsStore.Save(_s);
        SettingsWindow.Current?.Sync();
    }

    // ---------- 多屏镜像 ----------

    private static readonly List<DjWindow> MirrorWindows = new();

    public static int MirrorCount => MirrorWindows.Count;

    public static void AddMirror()
    {
        if (App.Settings.Mirrors.Count >= 5) return;
        CloseAllMirrors();
        App.Settings.Mirrors.Add(new MirrorSpot());
        CatSettingsStore.Save(App.Settings);
        OpenMirrors();
    }

    public static void RemoveMirror(int index)
    {
        CloseAllMirrors();
        if (index >= 0 && index < App.Settings.Mirrors.Count)
            App.Settings.Mirrors.RemoveAt(index);
        CatSettingsStore.Save(App.Settings);
        OpenMirrors();
    }

    /// <summary>启动时按配置把镜像窗口开回来。</summary>
    public static void RestoreMirrors()
    {
        CloseAllMirrors();
        OpenMirrors();
    }

    private static void OpenMirrors()
    {
        for (int i = 0; i < App.Settings.Mirrors.Count; i++)
        {
            var w = new DjWindow(App.Settings, i);
            w.Show();
            MirrorWindows.Add(w);
        }
    }

    public static void CloseAllMirrors()
    {
        var list = new List<DjWindow>(MirrorWindows);
        MirrorWindows.Clear();
        foreach (DjWindow w in list)
        {
            try
            {
                w._closing = true;
                w.Close();
            }
            catch { }
        }
    }

    /// <summary>设置改动要同步到主挂件和所有镜像。</summary>
    public static void ApplyAll()
    {
        Current?.ApplySettings();
        foreach (DjWindow w in new List<DjWindow>(MirrorWindows)) w.ApplySettings();
    }

    private void PersistPosition()
    {
        if (_s == null) return;

        if (_mirror >= 0)
        {
            // 镜像各存各的位置，主挂件的位置不能被覆盖。
            while (_s.Mirrors.Count <= _mirror) _s.Mirrors.Add(new MirrorSpot());
            if (WindowState == WindowState.Normal)
            {
                _s.Mirrors[_mirror].Left = Left;
                _s.Mirrors[_mirror].Top = Top;
            }
            CatSettingsStore.Save(_s);
            return;
        }

        if (WindowState == WindowState.Normal)
        {
            _s.Left = Left;
            _s.Top = Top;
        }
        CatSettingsStore.Save(_s);
    }

    // ---------- 交互 ----------

    private void Root_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_s.Locked || IsInteractive(e.OriginalSource as DependencyObject)) return;
        // 只有按住猫身/打碟台这些实体图形才拖拽，透明区域不响应
        if (!_cat.HitShape(e.GetPosition(_cat))) return;
        if (e.ClickCount == 2)
        {
            // 以前双击会在“完整 / 只剩猫 / 只剩进度条”之间循环，一不小心就把整只挂件
            // 切成一条线，而且状态写进配置，重启也回不来。现在挂件永远是一个整体：
            // 双击不改变形态，只吞掉事件，避免第二次点击又触发一次拖拽。
            e.Handled = true;
            return;
        }
        try
        {
            DragMove();
            PersistPosition();
        }
        catch
        {
        }
    }

    private void Root_RightClick(object sender, MouseButtonEventArgs e)
    {
        if (ContextMenu == null) return;
        ContextMenu.PlacementTarget = _root;
        ContextMenu.IsOpen = true;
        e.Handled = true;
    }

    private static bool IsInteractive(DependencyObject? src)
    {
        int guard = 0;
        while (src != null && guard++ < 40)
        {
            if (src is Button or Slider or System.Windows.Controls.Primitives.Thumb or TextBox)
                return true;
            src = VisualTreeHelper.GetParent(src);
        }
        return false;
    }

    /// <summary>收起形态已废弃，保留同名入口只为兼容旧调用点，行为一律是回到完整形态。</summary>
    private void ToggleCollapse() => EnsureFullForm();

    /// <summary>
    /// 把挂件强制拉回完整形态：修历史坏配置、修“只剩一根进度条 / 全透明”的唯一入口。
    /// 设置窗的“回到默认位置”和右键“恢复完整挂件”都会走到这里。
    /// </summary>
    public void EnsureFullForm()
    {
        bool dirty = false;
        if (_s.Collapse != CatCollapse.Full)
        {
            _s.Collapse = CatCollapse.Full;
            dirty = true;
        }
        if (_s.Opacity < 0.9)
        {
            _s.Opacity = 1.0;
            dirty = true;
        }
        if (_s.Scale < 0.7 || _s.Scale > 2.0)
        {
            _s.Scale = 1.0;
            dirty = true;
        }

        ApplyScale();
        ApplyStyle();
        ApplyCollapse();
        _root.UpdateLayout();
        FitWindow();
        if (dirty) CatSettingsStore.Save(_s);
    }

    private void ApplyCollapse()
    {
        // 自愈：旧配置 / 旧菜单 / 旧双击留下的非完整形态，在这里一律归零。
        // 不归零的话所有主体控件都是 Collapsed，桌面上就只剩一根进度条，重启也回不来。
        if (_s.Collapse != CatCollapse.Full) _s.Collapse = CatCollapse.Full;

        _catHost.Visibility = Visibility.Visible;
        _catHost.Height = Math.Round(CatHeight * _curScale);

        _titleLine.Visibility = Visibility.Visible;
        _lyricPrev.Visibility = _s.ShowLyrics ? Visibility.Visible : Visibility.Collapsed;
        _lyricCur.Visibility = _s.ShowLyrics ? Visibility.Visible : Visibility.Collapsed;
        _lyricNext.Visibility = _s.ShowLyrics ? Visibility.Visible : Visibility.Collapsed;
        _ctlHost.Visibility = Visibility.Visible;
        _deskBar.Visibility = _s.ShowDeskKeys ? Visibility.Visible : Visibility.Collapsed;
        _trackHost.Visibility = _s.ShowProgress ? Visibility.Visible : Visibility.Collapsed;

        _root.Padding = new Thickness(0, 10, 0, 9);
        _root.Width = BaseWidth * _curScale;
    }

    private double _curScale = 1;

    private void ApplyScale()
    {
        if (_layoutDepth > 24) { if (_layoutGuardHits++ < 3) BootLog("ApplyScale 递归保护 depth=" + _layoutDepth); return; }
        _layoutDepth++;
        try { ApplyScaleCore(); } finally { _layoutDepth--; }
    }

    private void ApplyScaleCore()
    {
        double scale = Math.Clamp(_s.Scale, 0.7, 2.0);
        _curScale = scale;
        // Do NOT scale the visual tree: window width and content width would disagree
        // and the right edge gets clipped. Change real pixel width instead.
        _root.RenderTransform = Transform.Identity;
        _root.Opacity = Math.Clamp(_s.Opacity, 0.3, 1.0);
        _root.Width = (_s.Collapse == CatCollapse.BarOnly ? 236 : BaseWidth) * scale;
        _catHost.Height = Math.Round(CatHeight * scale);
        FitWindow();

        Dispatcher.BeginInvoke(new Action(() =>
        {
            FitWindow();
            ClampToScreen();
            PersistPosition();
        }), DispatcherPriority.Background);
    }

    /// <summary>
    /// 窗口尺寸手动算。分层窗口下 SizeToContent 和 LayoutTransform 会互相触发测量，栈会直接overflow。
    /// </summary>
    /// <summary>诊断用：把内容换成极简版本，逐层定位崩溃点。</summary>

    public void SaveSnapshot(string path)
    {
        try
        {
            _root.UpdateLayout();
            try { System.IO.File.WriteAllText(@"D:\FrameLab\_shots\diag.txt", $"root={_root.ActualWidth:0.#}x{_root.ActualHeight:0.#} cat={_cat.ActualWidth:0.#}x{_cat.ActualHeight:0.#} host={_catHost.ActualWidth:0.#}x{_catHost.ActualHeight:0.#} win={ActualWidth:0.#}x{ActualHeight:0.#} rootW={_root.Width} collapse={_s.Collapse} rs={_cat.RenderSize} clip={_cat.Clip} music={_music.Title}|{_music.Artist}|{_music.SourceApp}|{_music.IsPlaying}|lyr={_lyrics.Lines.Count}|{_lyrics.Source}"); } catch { }
            var oldBg = _root.Background;
            var oldRt = _root.RenderTransform;
            _root.RenderTransform = Transform.Identity;
            _root.Background = new SolidColorBrush(Color.FromRgb(0x1A, 0x1C, 0x22));
            int w = (int)Math.Ceiling(_root.ActualWidth);
            int h = (int)Math.Ceiling(_root.ActualHeight);
            if (w < 10 || h < 10) return;
            var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(_root);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
            using var fs = System.IO.File.Create(path);
            enc.Save(fs);
            _root.Background = oldBg;
            _root.RenderTransform = oldRt;
        }
        catch
        {
        }
    }
    public void FitWindow()
    {
        if (_layoutDepth > 24) { if (_layoutGuardHits++ < 3) BootLog("FitWindow 递归保护 depth=" + _layoutDepth); return; }
        _layoutDepth++;
        try { FitWindowCore(); } finally { _layoutDepth--; }
    }

    private void FitWindowCore()
    {
        _root.Measure(new Size(300, double.PositiveInfinity));
        Size d = _root.DesiredSize;
        if (d.Width < 20 || d.Height < 20) return;

        double k = _curScale <= 0 ? 1 : _curScale;
        Width = Math.Round(d.Width) + 6;
        Height = Math.Round(d.Height) + 12;

        ClampToScreen();
    }

    public void ApplySettings()
    {
        Topmost = _s.AlwaysOnTop;
        ApplyScale();
        ApplyStyle();
        ApplyCollapse();
        ApplyThemeColors();
        _beat.SetSensitivity(_s.Sensitivity);
        _cat.Light = ThemeManager.IsLight;
        _cat.Saver = _s.PowerSaver;

        if (_frameTimer != null)
            _frameTimer.Interval = TimeSpan.FromMilliseconds(_s.PowerSaver ? 120 : FrameMs);

        ApplyHotkey();
        _cat.InvalidateVisual();
        _ = ReloadLyricsAsync();
    }

    private void ApplyStyle()
    {
        _root.CornerRadius = new CornerRadius(_s.Skin == CatSkin.Jelly ? 24 : 20);
        ApplyAcrylic();
        ApplyThemeColors();
    }

    private void ApplyThemeColors()
    {
        bool light = ThemeManager.IsLight;
        Color fg = light ? Color.FromRgb(0x1B, 0x14, 0x33) : Color.FromRgb(0xF5, 0xF1, 0xFF);
        Color fg2 = light ? Color.FromRgb(0x6B, 0x62, 0x85) : Color.FromRgb(0xB9, 0xAF, 0xD6);

        Brush main = new SolidColorBrush(fg);
        main.Freeze();
        Brush soft = new SolidColorBrush(fg2);
        soft.Freeze();

        _titleLine.Foreground = soft;
        _lyricCur.Foreground = main;
        _lyricPrev.Foreground = soft;
        _lyricNext.Foreground = soft;
        _timeLabel.Foreground = soft;

        Color rail = light ? Color.FromArgb(40, 0, 0, 0) : Color.FromArgb(46, 255, 255, 255);
        _rail.Background = new SolidColorBrush(rail);

        var accent = new LinearGradientBrush(
            Color.FromRgb(0xA7, 0x8B, 0xFA),
            Color.FromRgb(0x22, 0xD3, 0xEE),
            new Point(0, 0.5), new Point(1, 0.5));
        accent.Freeze();
        _fill.Background = accent;

        var knobBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xFF, 0xFF));
        knobBrush.Freeze();
        _knob.Fill = knobBrush;

        _playBtn.SetColor(main);
        foreach (Border b in _deskKeys)
        {
            if (b.Tag is TextBlock t) t.Foreground = soft;
        }

        _cat.Light = light;
        PaintRoot();

    }

    private void PaintRoot()
    {
        bool light = ThemeManager.IsLight;
        Color a, b;
        byte borderA;

        switch (_s.Skin)
        {
            case CatSkin.Glass:
                a = light ? Color.FromArgb(0xB4, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0xB4, 0x0B, 0x0F, 0x1A);
                b = light ? Color.FromArgb(0xB4, 0xF2, 0xF5, 0xFC) : Color.FromArgb(0xB4, 0x18, 0x11, 0x2E);
                borderA = light ? (byte)58 : (byte)70;
                break;
            case CatSkin.Jelly:
                a = light ? Color.FromArgb(0xE8, 0xF7, 0xF9, 0xFF) : Color.FromArgb(0xE8, 0x2A, 0x1F, 0x4A);
                b = light ? Color.FromArgb(0xE8, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0xE8, 0x10, 0x0A, 0x22);
                borderA = light ? (byte)90 : (byte)96;
                break;
            default:
                a = light ? Color.FromArgb(0xEE, 0xF7, 0xF9, 0xFD) : Color.FromArgb(0xE8, 0x1B, 0x12, 0x33);
                b = light ? Color.FromArgb(0xEE, 0xE9, 0xEF, 0xFA) : Color.FromArgb(0xE8, 0x0C, 0x12, 0x22);
                borderA = light ? (byte)46 : (byte)62;
                break;
        }

        // 没有底板：贴纸式的半透明只出现在各个功能块上
        _root.Background = Brushes.Transparent;
        _root.BorderBrush = null;
    }

    private void OnSystemThemeChanged()
    {
        ApplyThemeColors();
        ApplyAcrylic();
    }

    private void BuildContextMenu()
    {
        var menu = new ContextMenu
        {
            Background = new SolidColorBrush(Color.FromArgb(0xF7, 0xFF, 0xFF, 0xFF)),
            Foreground = new SolidColorBrush(Color.FromRgb(0x24, 0x1B, 0x3C)),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x33, 0x6D, 0x4A, 0xE0)),
            Padding = new Thickness(2, 4, 2, 4)
        };

        var lockItem = new MenuItem { Header = _s.Locked ? "解锁位置" : "锁定位置" };
        lockItem.Click += (_, _) =>
        {
            _s.Locked = !_s.Locked;
            lockItem.Header = _s.Locked ? "解锁位置" : "锁定位置";
            CatSettingsStore.Save(_s);
        };

        var settings = new MenuItem { Header = "打开设置窗口" };
        settings.Click += (_, _) => SettingsWindow.ShowOrFocus();

        var collapse = new MenuItem { Header = "恢复完整挂件（卡住时点这个）" };
        collapse.Click += (_, _) => ResetWidget();

        var quit = new MenuItem { Header = "退出打碟猫" };
        quit.Click += (_, _) => Shutdown();

        menu.Items.Add(lockItem);
        menu.Items.Add(settings);
        menu.Items.Add(collapse);
        menu.Items.Add(new Separator());
        menu.Items.Add(quit);
        ContextMenu = menu;
    }

    // ---------- 音乐 ----------

    private void OnMusicChanged() => RefreshMusicUi();

    private void OnTrackChanged()
    {
        _lyricIndex = -2;
        _ = ReloadLyricsAsync();
    }

    private async Task ReloadLyricsAsync()
    {
        string key = LyricsService.Key(_music.Title, _music.Artist);
        if (key == _trackKey && _lyrics.HasLyrics) return;
        _trackKey = key;

        LyricsDocument doc = await LyricsService.LoadAsync(_music.Title, _music.Artist, _s.OnlineLyrics);
        if (_closing) return;

        _lyrics = doc;
        _lyricIndex = -2;

        if (!doc.HasLyrics)
        {
            _lyricCur.Text = string.IsNullOrWhiteSpace(_music.Title) ? "打开播放器，我就开跳" : "这首歌还没有歌词";
            _lyricPrev.Text = "";
            _lyricNext.Text = string.IsNullOrWhiteSpace(_music.Title) ? "" : "把 .lrc 放进歌词文件夹即可";
        }
    }

    private void RefreshMusicUi()
    {
        bool playing = _music.IsPlaying;
        _cat.Playing = playing;
        _playBtn.SetIcon(playing ? Icons.Pause : Icons.Play);

        string title = _music.Title;
        string artist = _music.Artist;

        if (string.IsNullOrWhiteSpace(title))
            _titleLine.Text = "\u5207\u6B4C\u4E2D\u2026";
        else if (string.IsNullOrWhiteSpace(artist))
            _titleLine.Text = title;
        else
            _titleLine.Text = $"{title} · {artist}";
    }

    private async Task TogglePlayAsync()
    {
        bool ok = await _music.TogglePlayPauseAsync();
        if (ok) _cat.PokeButton(_music.IsPlaying);
        RefreshMusicUi();
    }


    private async Task PreviousAsync()
    {
        bool ok = await _music.PreviousAsync();
        if (ok)
        {
            _cat.PokeArm();
            _titleLine.Text = "\u5207\u6B4C\u4E2D\u2026";
        }
    }

    private void ToggleLyrics()
    {
        _s.ShowLyrics = !_s.ShowLyrics;
        CatSettingsStore.Save(_s);
        ApplyCollapse();
    }
    private async Task NextAsync()
    {
        bool ok = await _music.NextAsync();
        if (ok)
        {
            _cat.PokeArm();
            _titleLine.Text = "\u5207\u6B4C\u4E2D\u2026";
        }
    }

    /// <summary>打开独立设置窗口（挂件内不再有设置页）。</summary>
    public void OpenSettingsWindow() => SettingsWindow.ShowOrFocus();


    public void ReloadLyricsManually()
    {
        _trackKey = "";
        _ = ReloadLyricsAsync();
    }

    public void ResetPosition() => ResetWidget();

    /// <summary>
    /// 整只复位：形态、缩放、透明度、锁定、歌词/进度条开关全部回默认，再挪回右下角。
    /// 以前这个按钮只动位置，所以“重置位置”救不回被收成一条线的挂件。
    /// </summary>
    public void ResetWidget()
    {
        _s.Collapse = CatCollapse.Full;
        _s.Scale = 1.0;
        _s.Opacity = 1.0;
        _s.Locked = false;
        _s.ShowLyrics = true;
        _s.ShowProgress = true;
        _s.ShowDeskKeys = true;

        Show();
        ApplyScale();
        ApplyStyle();
        ApplyCollapse();
        ApplyThemeColors();
        _root.UpdateLayout();
        FitWindow();

        Rect work = SystemParameters.WorkArea;
        Left = work.Right - Width - 40;
        Top = work.Bottom - Height - 56;
        ClampToScreen();
        PersistPosition();
        Activate();
    }

    // ---------- 进度条 ----------

    private void Track_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_music.Duration.TotalSeconds <= 0) return;
        _draggingProgress = true;
        _track.CaptureMouse();
        SeekTo(e.GetPosition(_track).X);
        e.Handled = true;
    }

    private void Track_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_draggingProgress) return;
        SeekTo(e.GetPosition(_track).X);
        e.Handled = true;
    }

    private void Track_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_draggingProgress) return;
        _draggingProgress = false;
        _track.ReleaseMouseCapture();

        if (_seekPreview > TimeSpan.Zero) _ = _music.SeekAsync(_seekPreview);
        _seekPreview = TimeSpan.MinValue;
        e.Handled = true;
    }

    private void SeekTo(double x)
    {
        double w = _track.ActualWidth;
        if (w <= 1) return;
        double ratio = Math.Clamp(x / w, 0, 1);
        _seekPreview = TimeSpan.FromSeconds(_music.Duration.TotalSeconds * ratio);
        PaintProgress(ratio, _seekPreview);
    }

    private void PaintProgress(double ratio, TimeSpan position)
    {
        double w = _track.ActualWidth;
        if (w <= 1) return;

        _fill.Width = Math.Max(0, w * ratio);
        _knob.Margin = new Thickness(w * ratio - 4.25, 0, 0, 0);

        if (_music.Duration.TotalSeconds > 0)
        {
            _timeLabel.Text = Format(position);
            _timeLabel.Visibility = Visibility.Visible;
        }
        else
        {
            _timeLabel.Text = "";
        }
    }

    private static string Format(TimeSpan t)
    {
        if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        return t.TotalHours >= 1
            ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}"
            : $"{t.Minutes}:{t.Seconds:00}";
    }

    // ---------- 渲染循环 ----------

    private void OnRendering(object? sender, EventArgs e)
    {
        if (Environment.GetEnvironmentVariable("DJ_NOTICK") == "1") return;
        double now = _clock.Elapsed.TotalSeconds;
        double dt = now - _lastTick;
        if (dt * 1000 < FrameMs) return;
        _lastTick = now;

        if (!IsVisible || WindowState == WindowState.Minimized) return;

        try
        {
            Tick(Math.Min(dt, 0.12));
        }
        catch (Exception ex)
        {
            try
            {
                string log = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "dj-tick.log");
                if (new System.IO.FileInfo(log).Exists == false || new System.IO.FileInfo(log).Length < 400000)
                    System.IO.File.AppendAllText(log, DateTime.Now.ToString("HH:mm:ss.fff") + " " + ex.GetType().Name + " " + ex.Message + Environment.NewLine);
            }
            catch { }
        }
    }

    private void Tick(double dt)
    {
        _beat.Advance(dt);
        _cat.Advance(dt);

        // 进度
        if (!_draggingProgress)
        {
            double ratio = _music.Progress;
            if (_music.Duration.TotalSeconds <= 0) ratio = 0;
            PaintProgress(ratio, _music.Position);
        }

        UpdateLyric(dt);

    }

    private void UpdateLyric(double dt)
    {
        if (!_s.ShowLyrics || _s.Collapse != CatCollapse.Full) return;
        if (!_lyrics.HasLyrics) return;

        int idx = _lyrics.IndexAt(_music.Position);
        if (idx != _lyricIndex)
        {
            _lyricIndex = idx;
            _lyricFade = 0;

            string Current(int i) => i >= 0 && i < _lyrics.Lines.Count ? _lyrics.Lines[i].Text : "";

            _lyricPrev.Text = Current(idx - 1);
            _lyricCur.Text = Current(idx);
            _lyricNext.Text = Current(idx + 1);
        }

        if (_lyricFade < 1)
        {
            _lyricFade = Math.Min(1, _lyricFade + dt * 6);
            _lyricCur.Opacity = 0.35 + _lyricFade * 0.65;
        }
        else
        {
            _lyricCur.Opacity = 1;
        }

        _lyricPrev.Opacity = 0.42;
        _lyricNext.Opacity = 0.3;
    }

    // ---------- 圆角窗口 ----------

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int w, int h);

    [DllImport("user32.dll")]
    private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);

    // 分层窗口不能用 window region 裁剪，否则整窗不刷新
    private void UpdateRegion()
    {
    }
}

/// <summary>图标按钮：Border + Path 手写，不用 ControlTemplate，点击有弹性缩放。</summary>
internal sealed class DjIconButton : Border
{
    private readonly ShapePath _icon;
    private readonly ScaleTransform _scale = new(1, 1);
    private Color _color = Colors.White;
    private readonly bool _stroke;

    private static readonly Brush Idle = CreateIdle();

    private static Brush CreateIdle()
    {
        var b = new SolidColorBrush(Color.FromArgb(40, 0x08, 0x06, 0x10));
        b.Freeze();
        return b;
    }

    public DjIconButton(string data, double size, bool stroke, Action onClick)
    {
        _stroke = stroke;
        Width = 32;
        Height = 28;
        CornerRadius = new CornerRadius(9);
        Background = Idle;
        Cursor = Cursors.Hand;
        RenderTransformOrigin = new Point(0.5, 0.5);
        RenderTransform = _scale;

        _icon = new ShapePath
        {
            Data = Geometry.Parse(data),
            Stretch = Stretch.Uniform,
            Width = size,
            Height = size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            StrokeThickness = 1.6,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round
        };
        Child = _icon;

        MouseEnter += (_, _) =>
        {
            Background = new SolidColorBrush(Color.FromArgb(34, 167, 139, 250));
            _icon.Opacity = 1;
        };
        MouseLeave += (_, _) =>
        {
            Background = Idle;
            _icon.Opacity = 0.72;
            Scale(1, 90);
        };
        MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            Scale(0.84, 70);
        };
        MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            Scale(1, 140);
            onClick();
        };

        _icon.Opacity = 0.72;
        SetColor(new SolidColorBrush(_color));
    }

    public void SetIcon(string data) => _icon.Data = Geometry.Parse(data);

    public void SetColor(Brush brush)
    {
        if (_stroke)
        {
            _icon.Fill = null;
            _icon.Stroke = brush;
        }
        else
        {
            _icon.Stroke = null;
            _icon.Fill = brush;
        }
    }

    private void Scale(double to, int ms)
    {
        var anim = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        _scale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
        _scale.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
    }
}

internal static class Icons
{
    public const string Play = "M 1,1 L 11,6.5 L 1,12 Z";
    public const string Pause = "M 1,1 L 4.2,1 L 4.2,12 L 1,12 Z M 7.4,1 L 10.6,1 L 10.6,12 L 7.4,12 Z";
    public const string Next = "M 0,1 L 8,6.5 L 0,12 Z M 10,1 L 12,1 L 12,12 L 10,12 Z";
    public const string Settings = "M 1,3 L 11,3 M 1,6.5 L 11,6.5 M 1,10 L 11,10";
    public const string Prev = "M 10,1 L 2,6.5 L 10,12 Z M 0.6,1 L 2,1 L 2,12 L 0.6,12 Z";
    public const string Lyric = "M 1,2.4 L 10,2.4 M 1,6 L 8,6 M 1,9.6 L 6,9.6";
    public const string Volume = "M 1,4.7 L 4.3,4.7 L 7.8,1.9 L 7.8,11.1 L 4.3,8.3 L 1,8.3 Z M 9.4,4.2 A 3.7,3.7 0 0 1 9.4,8.8";
    public const string Window = "M 1.6,2.4 L 10.4,2.4 L 10.4,10.4 L 1.6,10.4 Z M 1.6,4.8 L 10.4,4.8 M 4,2.4 L 4,4.8";
}

/// <summary>全局快捷键模拟：上一桌面 / 显示桌面 / 锁屏。</summary>
internal static class DjKeys
{
    private const byte VK_CONTROL = 0x11;
    private const byte VK_LWIN = 0x5B;
    private const byte VK_LEFT = 0x25;
    private const byte VK_RIGHT = 0x27;
    private const byte VK_D = 0x44;
    private const byte VK_L = 0x4C;

    private const uint KEYUP = 0x0002;

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);

    private static void Tap(byte vk) => keybd_event(vk, 0, 0, UIntPtr.Zero);

    private static void Release(byte vk) => keybd_event(vk, 0, KEYUP, UIntPtr.Zero);

    public static void SendDesktop(bool next)
    {
        try
        {
            Tap(VK_CONTROL);
            Tap(VK_LWIN);
            Tap(next ? VK_RIGHT : VK_LEFT);
            Release(next ? VK_RIGHT : VK_LEFT);
            Release(VK_LWIN);
            Release(VK_CONTROL);
        }
        catch
        {
        }
    }

    public static void ShowDesktop()
    {
        try
        {
            Tap(VK_LWIN);
            Tap(VK_D);
            Release(VK_D);
            Release(VK_LWIN);
        }
        catch
        {
        }
    }

    public static void LockScreen()
    {
        try
        {
            Tap(VK_LWIN);
            Tap(VK_L);
            Release(VK_L);
            Release(VK_LWIN);
        }
        catch
        {
        }
    }
}