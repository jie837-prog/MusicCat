using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace MusicCat;

/// <summary>
/// Music Cat 的独立设置窗口。
/// 它与桌面挂件是两个平级窗口：挂件里不再有任何设置控件，设置也不会撑大挂件。
/// </summary>
public sealed class SettingsWindow : Window
{
    private const double W = 780;
    private const double H = 584;

    private static Color Accent => Palette.Pal(Color.FromRgb(0x6D, 0x4A, 0xE0));
    private static Color Accent2 => Palette.Pal(Color.FromRgb(0x22, 0xD3, 0xEE));
    private static Color TextMain => Palette.Pal(Color.FromRgb(0xF3, 0xEF, 0xFF));
    private static Color TextSoft => Palette.Pal(Color.FromRgb(0x9E, 0x94, 0xBE));

    public static SettingsWindow? Current { get; private set; }

    private readonly CatSettings _s;

    private ValueSlider _scale = null!;
    private ValueSlider _opacity = null!;
    private ValueSlider _sens = null!;
    private NeonToggle _lyrics = null!;
    private NeonToggle _deskKeys = null!;
    private NeonToggle _progress = null!;
    private NeonToggle _topmost = null!;
    private NeonToggle _lock = null!;
    private NeonToggle _autostart = null!;
    private Segmented _skin = null!;
    private Segmented _mode = null!;
    private Border _hotkeyBtn = null!;
    private StackPanel _mirrorList = null!;
    private TextBlock _mirrorLabel = null!;
    private bool _recording;
    private TextBlock _hint = null!;
    private ValueSlider _volume = null!;
    private NeonToggle _online = null!;
    private TextBlock _logBox = null!;
    private TextBlock _updateText = null!;
    private Border _progTrack = null!;
    private Border _progThumb = null!;
    private bool _maximized;
    private double _restoreLeft;
    private double _restoreTop;
    private Action<int>? _selectPage;
    private ScrollViewer? _right;

    public SettingsWindow(CatSettings settings)
    {
        _s = settings;

        Title = UiText.SettingsTitle;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = null;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = true;
        Topmost = false;
        SizeToContent = SizeToContent.Manual;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Width = W;
        Height = H;
        FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        UseLayoutRounding = true;

        try
        {
            string icon = System.IO.Path.Combine(AppContext.BaseDirectory, "Assets", "app-icon.png");
            if (System.IO.File.Exists(icon))
                Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri(icon));
        }
        catch { }

        PreviewKeyDown += (_, e) =>
        {
            if (_recording)
            {
                e.Handled = true;
                if (e.Key == System.Windows.Input.Key.Escape)
                {
                    _recording = false;
                    RefreshHotkeyText();
                    return;
                }
                CaptureHotkey(e);
                return;
            }

            if (e.Key == System.Windows.Input.Key.Escape)
            {
                e.Handled = true;
                CloseCurrent();
            }
        };
        Content = Build();

        SourceInitialized += (_, _) => PlaceWindow();
        Closed += (_, _) =>
        {
            if (ReferenceEquals(Current, this)) Current = null;
        };
    }

    public static void ShowOrFocus()
    {
        if (Current == null)
        {
            Current = new SettingsWindow(App.Settings);
            Current.Show();
            return;
        }

        Current.Show();
        Current.WindowState = WindowState.Normal;
        Current.Activate();
    }

    public static void CloseCurrent()
    {
        SettingsWindow? w = Current;
        Current = null;
        try { w?.Close(); } catch { }
    }

    /// <summary>改主题或语言后整窗重建：颜色与文案都是构建时求值的，重建最稳。</summary>
    private void RebuildSelf()
    {
        CatSettings s = _s;
        Current = null;
        try { Close(); } catch { }
        var w = new SettingsWindow(s);
        Current = w;
        w.Show();
        w.Activate();
    }

    public void SelectPage(int index) => _selectPage?.Invoke(index);

    public void SaveSnapshot(string path)
    {
        try
        {
            UpdateLayout();
            if (Content is not FrameworkElement root) return;
            int w = (int)Math.Ceiling(root.ActualWidth);
            int h = (int)Math.Ceiling(root.ActualHeight);
            if (w < 10 || h < 10) return;
            var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(root);
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
            using var fs = System.IO.File.Create(path);
            enc.Save(fs);
        }
        catch { }
    }

    private void PlaceWindow()
    {
        Rect work = SystemParameters.WorkArea;

        double left = double.IsNaN(_s.SettingsLeft) ? work.Right - W - 48 : _s.SettingsLeft;
        double top = double.IsNaN(_s.SettingsTop) ? work.Top + (work.Height - H) / 2 : _s.SettingsTop;

        left = Math.Max(work.Left + 8, Math.Min(left, work.Right - W - 8));
        top = Math.Max(work.Top + 8, Math.Min(top, work.Bottom - Math.Min(H, work.Height) - 8));

        Left = left;
        Top = top;
    }

    // ---------- 构建 ----------

    private FrameworkElement Build()
    {
        var root = new Border
        {
            CornerRadius = new CornerRadius(20),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x38, 0xA7, 0x8B, 0xFA))),
            Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0xF4, 0x0C, 0x0A, 0x16))),
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 28,
                ShadowDepth = 6,
                Opacity = 0.55
            }
        };

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) });

        grid.Children.Add(BuildHeader());

        // 外层不能是 ScrollViewer：一旦整窗滚动就会出现右边那条白条，
        // 而且切页后内容会停在半截不归零。滚动交给右侧内容区。
        var body = BuildBody();
        body.Margin = new Thickness(16, 4, 16, 8);
        Grid.SetRow(body, 1);
        grid.Children.Add(body);

        FrameworkElement footer = BuildFooter();
        Grid.SetRow(footer, 2);
        grid.Children.Add(footer);

        root.Child = grid;
        return root;
    }

    private FrameworkElement BuildHeader()
    {
        var bar = new Grid { Height = 54, Margin = new Thickness(18, 0, 12, 0) };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var dot = new Border
        {
            Width = 26,
            Height = 26,
            CornerRadius = new CornerRadius(9),
            VerticalAlignment = VerticalAlignment.Center,
            Background = new LinearGradientBrush(Accent, Accent2, new Point(0, 0), new Point(1, 1)),
            Child = new TextBlock
            {
                Text = "♪",
                FontSize = 14,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, -1, 0, 0)
            }
        };
        bar.Children.Add(dot);

        var titles = new StackPanel
        {
            Margin = new Thickness(10, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        titles.Children.Add(new TextBlock
        {
            Text = "Music Cat",
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(TextMain)
        });
        titles.Children.Add(new TextBlock
        {
            Text = UiText.Brand,
            FontSize = 9.5,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x7B, 0x72, 0x9C))),
            Margin = new Thickness(0, 1, 0, 0)
        });
        Grid.SetColumn(titles, 1);
        bar.Children.Add(titles);

        var winBtns = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        winBtns.Children.Add(WinButton("—", 15, () => WindowState = WindowState.Minimized, false));
        winBtns.Children.Add(WinButton("□", 12, ToggleMaximize, false));
        // 用 Preview + MouseDown：标题栏整体绑了 DragMove，冒泡阶段的 MouseUp 会被拖拽吞掉，
        // 这是"点 ✕ 没反应、只能任务管理器结束"的根因。
        winBtns.Children.Add(WinButton("✕", 11, CloseCurrent, true));

        Grid.SetColumn(winBtns, 2);
        bar.Children.Add(winBtns);

        bar.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left) return;
            try { DragMove(); } catch { }
            _s.SettingsLeft = Left;
            _s.SettingsTop = Top;
            CatSettingsStore.Save(_s);
        };

        return bar;
    }

    private FrameworkElement BuildBody()
    {
        var shell = new Grid();
        shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
        shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        // ---------- 左侧分类导航 ----------
        var nav = new StackPanel { Margin = new Thickness(12, 10, 6, 10) };
        var pages = new Grid { Margin = new Thickness(4, 4, 0, 4) };
        var navBtns = new List<Border>();
        string[] names = { UiText.NavGeneral, UiText.NavAppearance, UiText.NavFeatures, UiText.NavAbout };

        void Select(int index)
        {
            for (int i = 0; i < pages.Children.Count; i++)
                pages.Children[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
            _right?.ScrollToTop();
            for (int i = 0; i < navBtns.Count; i++)
            {
                bool on = i == index;
                navBtns[i].Background = new SolidColorBrush(on ? Palette.Pal(Color.FromArgb(0x3A, 0x8B, 0x6C, 0xFF)) : Palette.Pal(Color.FromArgb(0x00, 0, 0, 0)));
                if (navBtns[i].Child is TextBlock tb)
                {
                    tb.Foreground = new SolidColorBrush(on ? TextMain : TextSoft);
                    tb.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
                }
            }
        }

        _selectPage = Select;

        for (int i = 0; i < names.Length; i++)
        {
            int idx = i;
            var item = new Border
            {
                Height = 38,
                CornerRadius = new CornerRadius(11),
                Margin = new Thickness(0, 2, 0, 2),
                Padding = new Thickness(14, 0, 10, 0),
                Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0, 0, 0, 0))),
                Child = new TextBlock
                {
                    Text = names[i],
                    FontSize = 12.5,
                    VerticalAlignment = VerticalAlignment.Center,
                    Foreground = new SolidColorBrush(TextSoft)
                }
            };
            item.MouseLeftButtonUp += (_, e) => { Select(idx); e.Handled = true; };
            item.Cursor = Cursors.Hand;
            navBtns.Add(item);
            nav.Children.Add(item);
        }

        // ---------- 通用 ----------
        var general = new StackPanel();

        var sizeCard = Card(UiText.CardSize);
        _scale = new ValueSlider(70, 200, _s.Scale * 100, v =>
        {
            _s.Scale = v / 100.0;
            Push();
        }, v => $"{v:0}%");
        sizeCard.Add(Row(UiText.RowWidgetSize, _scale));

        _opacity = new ValueSlider(40, 100, _s.Opacity * 100, v =>
        {
            _s.Opacity = v / 100.0;
            Push();
        }, v => $"{v:0}%");
        sizeCard.Add(Row(UiText.RowOpacity, _opacity));
        general.Children.Add(sizeCard);

        var behave = Card(UiText.CardBehavior);
        _topmost = ToggleRow(behave, UiText.AlwaysOnTop, _s.AlwaysOnTop, on => { _s.AlwaysOnTop = on; Push(); });
        _lock = ToggleRow(behave, UiText.LockPosition, _s.Locked, on => { _s.Locked = on; Push(); });
        _autostart = ToggleRow(behave, UiText.Autostart, AutostartService.IsEnabled(), on =>
        {
            AutostartService.SetEnabled(on);
        });
        general.Children.Add(behave);

        // ---------- 外观 ----------
        var lookPage = new StackPanel();

        // 主题 / 语言：切换后整窗重建，所有取色和文案立刻生效
        var themeCard = Card(UiText.CardTheme);
        themeCard.Add(new Segmented(
            new[] { UiText.ThemeSystem, UiText.ThemeDark, UiText.ThemeLight },
            (int)_s.Theme, i =>
            {
                _s.Theme = (CatTheme)i;
                CatSettingsStore.Save(_s);
                ThemeManager.Apply(_s.Theme);
                RebuildSelf();
            }));
        lookPage.Children.Add(themeCard);

        var langCard = Card(UiText.CardLanguage);
        langCard.Add(new Segmented(
            new[] { UiText.LangZh, UiText.LangEn },
            (int)_s.Language, i =>
            {
                _s.Language = (CatLanguage)i;
                UiText.Lang = _s.Language;
                CatSettingsStore.Save(_s);
                RebuildSelf();
            }));
        lookPage.Children.Add(langCard);

        var skinCard = Card(UiText.CardSkin);
        _skin = new Segmented(new[] { UiText.SkinDark, UiText.SkinGlass, UiText.SkinJelly }, (int)_s.Skin, i =>
        {
            _s.Skin = (CatSkin)i;
            Push();
        });
        skinCard.Add(_skin);
        lookPage.Children.Add(skinCard);

        var content = Card(UiText.CardContent);
        _lyrics = ToggleRow(content, UiText.ShowLyrics, _s.ShowLyrics, on => { _s.ShowLyrics = on; Push(); });
        _progress = ToggleRow(content, UiText.ShowProgress, _s.ShowProgress, on => { _s.ShowProgress = on; Push(); });
        lookPage.Children.Add(content);

        // 收起形态已彻底移除：挂件永远是一个整体，避免再被切成一根进度条。

        // ---------- 功能 ----------
        var func = new StackPanel();

        var beatCard = Card(UiText.CardBeat);
        _online = ToggleRow(beatCard, UiText.OnlineLyrics, _s.OnlineLyrics, on => { _s.OnlineLyrics = on; Push(); });
        _sens = new ValueSlider(40, 250, _s.Sensitivity * 100, v =>
        {
            _s.Sensitivity = v / 100.0;
            Push();
        }, v => $"{v:0}%");
        beatCard.Add(Row(UiText.RowSensitivity, _sens));

        _volume = new ValueSlider(0, 100, GetSystemVolume() * 100, v => SetSystemVolume(v / 100.0), v => $"{v:0}");
        beatCard.Add(Row(UiText.RowVolume, _volume));
        func.Children.Add(beatCard);

        // 运行模式
        var modeCard = Card(UiText.CardMode);
        _mode = new Segmented(new[] { UiText.ModePerformance, UiText.ModeSaver }, _s.PowerSaver ? 1 : 0, i =>
        {
            _s.PowerSaver = i == 1;
            Push();
        });
        modeCard.Add(_mode);
        modeCard.Add(new TextBlock
        {
            Text = UiText.SaverHint,
            FontSize = 9.5,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x74, 0x6B, 0x92))),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(6, 8, 6, 2)
        });
        func.Children.Add(modeCard);

        // 快捷键
        var hotCard = Card(UiText.CardHotkey);
        _hotkeyBtn = Action(HotkeyText(), BeginHotkeyCapture);
        hotCard.Add(Row(UiText.RowTopmostHotkey, _hotkeyBtn));
        hotCard.Add(new TextBlock
        {
            Text = UiText.HotkeyHint,
            FontSize = 9.5,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x74, 0x6B, 0x92))),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(6, 4, 6, 2)
        });
        func.Children.Add(hotCard);

        // 多屏镜像
        var mirrorCard = Card(UiText.CardMirror);
        _mirrorLabel = new TextBlock
        {
            FontSize = 10.5,
            Foreground = new SolidColorBrush(TextMain),
            Margin = new Thickness(6, 2, 6, 2)
        };
        mirrorCard.Add(_mirrorLabel);
        _mirrorList = new StackPanel();
        mirrorCard.Add(_mirrorList);
        var mirrorOps = new WrapPanel { Margin = new Thickness(0, 6, 0, 2) };
        mirrorOps.Children.Add(Action(UiText.AddMirror, () =>
        {
            if (_s.Mirrors.Count >= 5) return;
            DjWindow.AddMirror();
            RefreshMirrorList();
        }));
        mirrorOps.Children.Add(Action(UiText.RemoveAllMirrors, () =>
        {
            DjWindow.CloseAllMirrors();
            _s.Mirrors.Clear();
            CatSettingsStore.Save(_s);
            RefreshMirrorList();
        }));
        mirrorCard.Add(mirrorOps);
        mirrorCard.Add(new TextBlock
        {
            Text = UiText.MirrorHint,
            FontSize = 9.5,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x74, 0x6B, 0x92))),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(6, 4, 6, 2)
        });
        func.Children.Add(mirrorCard);
        RefreshMirrorList();

        var ops = Card(UiText.CardOps);
        var opsRow = new WrapPanel { Margin = new Thickness(0, 4, 0, 2) };
        opsRow.Children.Add(Action(UiText.ReloadLyrics, () => DjWindow.Current?.ReloadLyricsManually()));
        opsRow.Children.Add(Action(UiText.ResetPosition, () => DjWindow.Current?.ResetPosition()));
        opsRow.Children.Add(Action(UiText.LyricsFolder, () => OpenFolder(CatSettingsStore.LyricsDir)));
        opsRow.Children.Add(Action(UiText.LogFolder, () => OpenFolder(LogDir())));
        ops.Add(opsRow);
        func.Children.Add(ops);

        _hint = new TextBlock
        {
            Text = UiText.OpsHint,
            FontSize = 9.5,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x74, 0x6B, 0x92))),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(6, 4, 6, 10)
        };
        func.Children.Add(_hint);

        // ---------- 关于 ----------
        var about = new StackPanel();

        var logCard = Card(UiText.CardLog);
        _logBox = new TextBlock
        {
            FontFamily = new FontFamily("Consolas, Microsoft YaHei UI"),
            FontSize = 10,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x9C, 0x93, 0xC4))),
            TextWrapping = TextWrapping.Wrap,
            Text = TailLog(),
            Margin = new Thickness(2, 4, 2, 6)
        };
        logCard.Add(new ScrollViewer
        {
            Content = _logBox,
            MaxHeight = 132,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Margin = new Thickness(0, 0, 0, 2)
        });
        var logRow = new WrapPanel();
        logRow.Children.Add(Action(UiText.Refresh, () => _logBox.Text = TailLog()));
        logRow.Children.Add(Action(UiText.OpenLogFolder, () => OpenFolder(LogDir())));
        logCard.Add(logRow);
        about.Children.Add(logCard);

        var linkCard = Card(UiText.CardLinks);
        var links = new WrapPanel { Margin = new Thickness(0, 4, 0, 2) };
        links.Children.Add(Action(UiText.OpenSite, () => OpenUrl(UpdateService.SiteUrl)));
        links.Children.Add(Action(UiText.OpenLyricsFolder, () => OpenFolder(CatSettingsStore.LyricsDir)));
        linkCard.Add(links);
        about.Children.Add(linkCard);

        var updCard = Card(UiText.CardUpdate);
        _updateText = new TextBlock
        {
            Text = string.Format(UiText.CurrentVersion, UpdateService.Current),
            FontSize = 11,
            Foreground = new SolidColorBrush(TextSoft),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 2, 2, 6)
        };
        updCard.Add(_updateText);

        var progTrack = new Border
        {
            Height = 3,
            CornerRadius = new CornerRadius(1.5),
            Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF))),
            Margin = new Thickness(2, 4, 2, 8),
            ClipToBounds = true,
            Visibility = Visibility.Collapsed
        };
        var progThumb = new Border
        {
            Width = 96,
            Height = 3,
            CornerRadius = new CornerRadius(1.5),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Background = new LinearGradientBrush(Accent, Accent2, new Point(0, 0), new Point(1, 0)),
            RenderTransform = new TranslateTransform(-96, 0)
        };
        progTrack.Child = progThumb;
        _progTrack = progTrack;
        _progThumb = progThumb;
        updCard.Add(progTrack);
        var updRow = new WrapPanel();
        updRow.Children.Add(Action(UiText.CheckUpdate, () => _ = CheckUpdateAsync()));
        updRow.Children.Add(Action(UiText.OpenDownload, () => OpenUrl(UpdateService.SiteUrl)));
        updCard.Add(updRow);
        about.Children.Add(updCard);

        var histCard = Card(UiText.CardChangelog);
        var histRow = new WrapPanel { Margin = new Thickness(0, 4, 0, 2) };
        histRow.Children.Add(Action(UiText.ViewHistory, ChangelogWindow.ShowOrFocus));
        histCard.Add(histRow);
        histCard.Add(new TextBlock
        {
            Text = UiText.ChangelogHint,
            FontSize = 10,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x74, 0x6B, 0x92))),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 4, 2, 4)
        });
        about.Children.Add(histCard);

        var verCard = Card(UiText.CardVersion);
        verCard.Add(new TextBlock
        {
            Text = UiText.AppName + "   " + UpdateService.Current,
            FontSize = 11,
            Foreground = new SolidColorBrush(TextSoft),
            Margin = new Thickness(2, 2, 2, 6)
        });
        verCard.Add(new TextBlock
        {
            Text = UiText.Author,
            FontSize = 10,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x74, 0x6B, 0x92))),
            Margin = new Thickness(2, 0, 2, 8)
        });
        about.Children.Add(verCard);

        pages.Children.Add(general);
        pages.Children.Add(lookPage);
        pages.Children.Add(func);
        pages.Children.Add(about);

        // 白条滚动条用户明确不要：Hidden 只是不画条，滚轮照常能滚。
        _right = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(6, 12, 10, 12),
            Content = pages
        };

        shell.Children.Add(nav);
        Grid.SetColumn(_right, 1);
        shell.Children.Add(_right);

        Select(0);
        return shell;
    }

    private static string LogDir() => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FrameLab", "MusicCat", "logs");

    private static string TailLog()
    {
        try
        {
            string dir = LogDir();
            if (!System.IO.Directory.Exists(dir)) return UiText.NoLog;

            var file = new System.IO.DirectoryInfo(dir).GetFiles("*.log")
                .OrderByDescending(f => f.LastWriteTime)
                .FirstOrDefault();
            if (file == null) return UiText.NoLog;

            string[] lines = System.IO.File.ReadAllLines(file.FullName);
            return string.Join("\n", lines.Skip(Math.Max(0, lines.Length - 26)));
        }
        catch
        {
            return UiText.LogReadFail;
        }
    }

    private async Task CheckUpdateAsync()
    {
        _updateText.Text = UiText.Checking;
        StartProgress();
        UpdateInfo? info = await UpdateService.CheckAsync();
        StopProgress();
        if (info == null)
        {
            _updateText.Text = UiText.UpdateUnreachable;
            return;
        }
        _updateText.Text = info.IsNewer
            ? string.Format(UiText.UpdateAvailable, info.Version) + (string.IsNullOrWhiteSpace(info.Notes) ? "" : "\n" + info.Notes)
            : string.Format(UiText.UpToDate, UpdateService.Current);
    }

    private static Border WinButton(string glyph, double size, System.Action onClick, bool danger)
    {
        var bd = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(9),
            Margin = new Thickness(6, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.Hand,
            Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF))),
            Child = new TextBlock
            {
                Text = glyph,
                FontSize = size,
                Foreground = new SolidColorBrush(TextSoft),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        bd.MouseEnter += (_, _) => bd.Background = new SolidColorBrush(danger
            ? Palette.Pal(Color.FromArgb(0x3A, 0xE0, 0x4A, 0x6D))
            : Palette.Pal(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)));
        bd.MouseLeave += (_, _) => bd.Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF)));
        bd.PreviewMouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            onClick();
        };
        return bd;
    }

    private void ToggleMaximize()
    {
        if (_maximized)
        {
            _maximized = false;
            Topmost = false;
            Width = W;
            Height = H;
            Left = _restoreLeft;
            Top = _restoreTop;
            return;
        }

        _restoreLeft = Left;
        _restoreTop = Top;
        _maximized = true;

        // 真正的全屏最大化：铺满整块显示器并盖住任务栏，跟资源管理器贴顶最大化一致。
        Rect area = ScreenBoundsOf(this);
        Left = area.Left;
        Top = area.Top;
        Width = area.Width;
        Height = area.Height;
        Topmost = true;
    }

    private static Rect ScreenBoundsOf(Window w)
    {
        try
        {
            IntPtr h = new System.Windows.Interop.WindowInteropHelper(w).Handle;
            var sc = System.Windows.Forms.Screen.FromHandle(h);
            var src = PresentationSource.FromVisual(w);
            Matrix m = src?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
            var b = sc.Bounds;
            Point tl = m.Transform(new Point(b.Left, b.Top));
            Point br = m.Transform(new Point(b.Right, b.Bottom));
            return new Rect(tl, br);
        }
        catch
        {
            return SystemParameters.WorkArea;
        }
    }

    private void StartProgress()
    {
        if (_progTrack == null) return;
        _progTrack.Visibility = Visibility.Visible;
        if (_progThumb.RenderTransform is TranslateTransform tt)
        {
            var anim = new DoubleAnimation(-96, 420, TimeSpan.FromMilliseconds(1150))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            tt.BeginAnimation(TranslateTransform.XProperty, anim);
        }
    }

    private void StopProgress()
    {
        if (_progTrack == null) return;
        if (_progThumb.RenderTransform is TranslateTransform tt)
            tt.BeginAnimation(TranslateTransform.XProperty, null);
        _progTrack.Visibility = Visibility.Collapsed;
    }

    public static void OpenUrlStatic(string url) => OpenUrl(url);

    private static void OpenFolder(string path)
    {
        try
        {
            System.IO.Directory.CreateDirectory(path);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch { }
    }

    private static void OpenUrl(string url)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch { }
    }

    private NAudio.CoreAudioApi.MMDeviceEnumerator? _volEnum;

    private double GetSystemVolume()
    {
        try
        {
            _volEnum ??= new NAudio.CoreAudioApi.MMDeviceEnumerator();
            using var dev = _volEnum.GetDefaultAudioEndpoint(
                NAudio.CoreAudioApi.DataFlow.Render, NAudio.CoreAudioApi.Role.Multimedia);
            return dev.AudioEndpointVolume.MasterVolumeLevelScalar;
        }
        catch
        {
            return 0.6;
        }
    }

    private void SetSystemVolume(double scalar)
    {
        try
        {
            _volEnum ??= new NAudio.CoreAudioApi.MMDeviceEnumerator();
            using var dev = _volEnum.GetDefaultAudioEndpoint(
                NAudio.CoreAudioApi.DataFlow.Render, NAudio.CoreAudioApi.Role.Multimedia);
            dev.AudioEndpointVolume.MasterVolumeLevelScalar = (float)Math.Clamp(scalar, 0, 1);
        }
        catch { }
    }

    private FrameworkElement BuildFooter()
    {
        var wrap = new Border
        {
            Padding = new Thickness(16, 10, 16, 14),
            BorderThickness = new Thickness(0, 1, 0, 0),
            BorderBrush = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x1E, 0xFF, 0xFF, 0xFF)))
        };

        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { Orientation = Orientation.Horizontal };
        left.Children.Add(Action(UiText.Done, CloseCurrent));
        left.Children.Add(Action(UiText.ReloadLyrics, () => DjWindow.Current?.ReloadLyricsManually()));
        left.Children.Add(Action(UiText.BackToDefault, () => DjWindow.Current?.ResetPosition()));
        row.Children.Add(left);

        var quit = Action(UiText.QuitApp, App.ExitApp);
        quit.Margin = new Thickness(4, 0, 0, 0);
        Grid.SetColumn(quit, 1);
        row.Children.Add(quit);

        wrap.Child = row;
        return wrap;
    }

    // ---------- 构件 ----------

    private static CardPanel Card(string title) => new(title);

    private FrameworkElement Row(string label, FrameworkElement control)
    {
        var g = new Grid { Margin = new Thickness(0, 6, 0, 4) };
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        head.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11,
            Foreground = new SolidColorBrush(TextMain),
            VerticalAlignment = VerticalAlignment.Center
        });

        if (control is ValueSlider vs)
        {
            var val = new TextBlock
            {
                Text = vs.Text,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(TextSoft),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            vs.ValueText = val;
            Grid.SetColumn(val, 1);
            head.Children.Add(val);
        }

        g.Children.Add(head);
        Grid.SetRow(control, 1);
        g.Children.Add(control);
        return g;
    }

    private FrameworkElement Section(string label, FrameworkElement control)
    {
        var g = new StackPanel { Margin = new Thickness(0, 8, 0, 2) };
        g.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11,
            Foreground = new SolidColorBrush(TextMain),
            Margin = new Thickness(0, 0, 0, 6)
        });
        g.Children.Add(control);
        return g;
    }

    private NeonToggle ToggleRow(CardPanel parent, string label, bool state, Action<bool> onChanged)
    {
        var g = new Grid { Margin = new Thickness(0, 7, 0, 7) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        g.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11,
            Foreground = new SolidColorBrush(TextMain),
            VerticalAlignment = VerticalAlignment.Center
        });

        var t = new NeonToggle(state);
        t.Toggled += onChanged;
        Grid.SetColumn(t, 1);
        g.Children.Add(t);
        parent.Add(g);
        return t;
    }

    private Border Action(string text, Action action)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = 10,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0xC9, 0xBF, 0xE6))),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var bd = new Border
        {
            Child = label,
            Height = 30,
            Padding = new Thickness(12, 0, 12, 0),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 0, 6, 0),
            Cursor = Cursors.Hand,
            Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF)))
        };

        bd.MouseEnter += (_, _) => bd.Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x4A, 0x6D, 0x4A, 0xE0)));
        bd.MouseLeave += (_, _) => bd.Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF)));
        bd.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            action();
        };
        bd.MouseLeftButtonDown += (_, e) => e.Handled = true;

        return bd;
    }

    // ---------- 同步与保存 ----------

    private void Push()
    {
        CatSettingsStore.Save(_s);
        DjWindow.ApplyAll();
    }

    /// <summary>外部（托盘、右键菜单）改了配置后回填界面。</summary>
    public void Sync()
    {
        if (_scale != null) _scale.SetSilent(_s.Scale * 100);
        if (_opacity != null) _opacity.SetSilent(_s.Opacity * 100);
        if (_sens != null) _sens.SetSilent(_s.Sensitivity * 100);
        if (_lyrics != null) _lyrics.SetSilent(_s.ShowLyrics);
        if (_deskKeys != null) _deskKeys.SetSilent(_s.ShowDeskKeys);
        if (_progress != null) _progress.SetSilent(_s.ShowProgress);
        if (_topmost != null) _topmost.SetSilent(_s.AlwaysOnTop);
        if (_lock != null) _lock.SetSilent(_s.Locked);
        if (_autostart != null) _autostart.SetSilent(AutostartService.IsEnabled());
        if (_skin != null) _skin.SetSilent((int)_s.Skin);
        if (_mode != null) _mode.SetSilent(_s.PowerSaver ? 1 : 0);
        RefreshHotkeyText();
        RefreshMirrorList();
    }

    // ---------- 快捷键 ----------

    private string HotkeyText()
    {
        var sb = new System.Text.StringBuilder();
        uint m = _s.HotkeyMod;
        if ((m & 0x2) != 0) sb.Append("Ctrl + ");
        if ((m & 0x1) != 0) sb.Append("Alt + ");
        if ((m & 0x4) != 0) sb.Append("Shift + ");
        if ((m & 0x8) != 0) sb.Append("Win + ");
        Key key = KeyInterop.KeyFromVirtualKey((int)_s.HotkeyKey);
        sb.Append(key.ToString());
        return sb.ToString();
    }

    private void RefreshHotkeyText()
    {
        if (!_recording && _hotkeyBtn?.Child is TextBlock tb) tb.Text = HotkeyText();
    }

    private void BeginHotkeyCapture()
    {
        _recording = true;
        if (_hotkeyBtn.Child is TextBlock tb) tb.Text = UiText.PressHotkey;
        Activate();
        Focus();
        Keyboard.Focus(this);
    }

    private void CaptureHotkey(KeyEventArgs e)
    {
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (IsModifierKey(key)) return;

        ModifierKeys mods = Keyboard.Modifiers;
        uint m = 0;
        if ((mods & ModifierKeys.Control) != 0) m |= 0x2;
        if ((mods & ModifierKeys.Alt) != 0) m |= 0x1;
        if ((mods & ModifierKeys.Shift) != 0) m |= 0x4;
        if ((mods & ModifierKeys.Windows) != 0) m |= 0x8;
        if (m == 0) return;

        _s.HotkeyMod = m;
        _s.HotkeyKey = (uint)KeyInterop.VirtualKeyFromKey(key);
        CatSettingsStore.Save(_s);
        DjWindow.Current?.ApplyHotkey();
        _recording = false;
        RefreshHotkeyText();
    }

    private static bool IsModifierKey(Key k) =>
        k is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
          or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin
          or Key.System or Key.None;

    // ---------- 镜像 ----------

    private void RefreshMirrorList()
    {
        if (_mirrorList == null) return;
        _mirrorList.Children.Clear();

        int n = _s.Mirrors.Count;
        if (_mirrorLabel != null) _mirrorLabel.Text = string.Format(UiText.MirrorCount, n);

        if (n == 0)
        {
            _mirrorList.Children.Add(new TextBlock
            {
                Text = UiText.NoMirror,
                FontSize = 9.5,
                Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x74, 0x6B, 0x92))),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(6, 2, 6, 2)
            });
            return;
        }

        var screens = System.Windows.Forms.Screen.AllScreens;
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            string where = screens.Length > 1
                ? string.Format(UiText.ScreenN, Math.Min(i + 1, screens.Length - 1) + 1)
                : UiText.PrimaryScreen;
            _mirrorList.Children.Add(Row(string.Format(UiText.MirrorRow, i + 1, where), Action(UiText.Delete, () =>
            {
                DjWindow.RemoveMirror(idx);
                RefreshMirrorList();
            })));
        }
    }
}

/// <summary>卡片：标题 + 内容区，内容用 Add 追加。</summary>
internal sealed class CardPanel : StackPanel
{
    private readonly StackPanel _inner = new();

    public CardPanel(string title)
    {
        Margin = new Thickness(0, 0, 0, 10);

        Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 10,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x8A, 0x7E, 0xB0))),
            Margin = new Thickness(2, 0, 0, 6)
        });

        var card = new Border
        {
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(12, 10, 12, 12),
            Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x0E, 0xFF, 0xFF, 0xFF))),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF))),
            Child = _inner
        };

        Children.Add(card);
    }

    public void Add(UIElement element) => _inner.Children.Add(element);
}

/// <summary>自绘滑杆：细轨 + 渐变填充 + 发光圆点。</summary>
internal sealed class ValueSlider : FrameworkElement
{
    private readonly double _min;
    private readonly double _max;
    private readonly Action<double> _changed;
    private readonly Func<double, string> _format;
    private double _value;
    private bool _drag;

    public TextBlock? ValueText { get; set; }

    public string Text => _format(_value);

    public ValueSlider(double min, double max, double value, Action<double> changed, Func<double, string> format)
    {
        _min = min;
        _max = max;
        _value = Math.Clamp(value, min, max);
        _changed = changed;
        _format = format;

        Height = 26;
        Cursor = Cursors.Hand;
        Margin = new Thickness(0, 2, 0, 0);

        MouseLeftButtonDown += (_, e) =>
        {
            _drag = true;
            CaptureMouse();
            Apply(e.GetPosition(this).X);
            e.Handled = true;
        };
        MouseMove += (_, e) =>
        {
            if (!_drag) return;
            Apply(e.GetPosition(this).X);
        };
        MouseLeftButtonUp += (_, e) =>
        {
            _drag = false;
            ReleaseMouseCapture();
            e.Handled = true;
        };
    }

    public void SetSilent(double v)
    {
        _value = Math.Clamp(v, _min, _max);
        if (ValueText != null) ValueText.Text = Text;
        InvalidateVisual();
    }

    private void Apply(double x)
    {
        double w = Math.Max(1, ActualWidth);
        double ratio = Math.Clamp(x / w, 0, 1);
        double v = _min + (_max - _min) * ratio;
        if (Math.Abs(v - _value) < 0.01) return;

        _value = v;
        if (ValueText != null) ValueText.Text = Text;
        InvalidateVisual();
        _changed(v);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth;
        double h = ActualHeight;
        if (w <= 2 || h <= 2) return;

        double cy = h / 2;
        double ratio = (_value - _min) / (_max - _min);
        double x = 7 + (w - 14) * ratio;

        var rail = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x2E, 0xFF, 0xFF, 0xFF)));
        rail.Freeze();
        dc.DrawRoundedRectangle(rail, null, new Rect(7, cy - 2, w - 14, 4), 2, 2);

        var fillBrush = new LinearGradientBrush(
            Palette.Pal(Color.FromRgb(0x6D, 0x4A, 0xE0)),
            Palette.Pal(Color.FromRgb(0x22, 0xD3, 0xEE)),
            new Point(0, 0.5), new Point(1, 0.5));
        fillBrush.Freeze();
        dc.DrawRoundedRectangle(fillBrush, null, new Rect(7, cy - 2, Math.Max(0, x - 7), 4), 2, 2);

        var glow = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x3C, 0xA7, 0x8B, 0xFA)));
        glow.Freeze();
        dc.DrawEllipse(glow, null, new Point(x, cy), 9, 9);

        var knob = new SolidColorBrush(Colors.White);
        knob.Freeze();
        dc.DrawEllipse(knob, null, new Point(x, cy), 5.5, 5.5);
    }
}

/// <summary>胶囊开关。</summary>
internal sealed class NeonToggle : Border
{
    private readonly Border _knob;
    private readonly TranslateTransform _tt = new();
    private bool _on;

    public event Action<bool>? Toggled;

    public NeonToggle(bool state)
    {
        _on = state;

        Width = 38;
        Height = 20;
        CornerRadius = new CornerRadius(10);
        Cursor = Cursors.Hand;
        BorderThickness = new Thickness(0);

        _knob = new Border
        {
            Width = 16,
            Height = 16,
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(2, 0, 0, 0),
            Background = Brushes.White,
            RenderTransform = _tt
        };
        Child = _knob;

        Paint(false);

        MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            if (App.Settings.Locked && _isLock) return;
            _on = !_on;
            Paint(true);
            Toggled?.Invoke(_on);
        };
    }

    private bool _isLock;

    public void SetSilent(bool state)
    {
        _on = state;
        Paint(false);
    }

    public void MarkLock()
    {
        _isLock = true;
    }

    private void Paint(bool animate)
    {
        Background = new SolidColorBrush(_on
            ? Palette.Pal(Color.FromRgb(0x6D, 0x4A, 0xE0))
            : Palette.Pal(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF)));

        double to = _on ? 18 : 0;
        if (animate)
        {
            var anim = new DoubleAnimation(to, TimeSpan.FromMilliseconds(130))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            _tt.BeginAnimation(TranslateTransform.XProperty, anim);
        }
        else
        {
            _tt.BeginAnimation(TranslateTransform.XProperty, null);
            _tt.X = to;
        }
    }
}

/// <summary>分段选择器。</summary>
internal sealed class Segmented : Grid
{
    private readonly List<Border> _cells = new();
    private readonly List<TextBlock> _texts = new();
    private int _index;

    public event Action<int>? Changed;

    public Segmented(string[] items, int index, Action<int> changed)
    {
        _index = Math.Clamp(index, 0, items.Length - 1);
        Height = 32;
        Margin = new Thickness(0, 2, 0, 2);
        Changed += changed;

        for (int i = 0; i < items.Length; i++)
        {
            ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var text = new TextBlock
            {
                Text = items[i],
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var cell = new Border
            {
                Child = text,
                CornerRadius = new CornerRadius(9),
                Margin = new Thickness(i == 0 ? 0 : 2, 0, i == items.Length - 1 ? 0 : 2, 0),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };

            int captured = i;
            cell.MouseLeftButtonUp += (_, e) =>
            {
                e.Handled = true;
                if (_index == captured) return;
                _index = captured;
                Paint();
                Changed?.Invoke(captured);
            };

            _cells.Add(cell);
            _texts.Add(text);
            Grid.SetColumn(cell, i);
            Children.Add(cell);
        }

        Paint();
    }

    public void SetSilent(int index)
    {
        _index = Math.Clamp(index, 0, _cells.Count - 1);
        Paint();
    }

    private void Paint()
    {
        for (int i = 0; i < _cells.Count; i++)
        {
            bool on = i == _index;
            _cells[i].Background = on
                ? new LinearGradientBrush(
                    Palette.Pal(Color.FromArgb(0xE0, 0x6D, 0x4A, 0xE0)),
                    Palette.Pal(Color.FromArgb(0xE0, 0x4A, 0x8C, 0xE0)),
                    new Point(0, 0), new Point(1, 1))
                : new SolidColorBrush(Palette.Pal(Color.FromArgb(0x16, 0xFF, 0xFF, 0xFF)));

            _texts[i].Foreground = on
                ? Brushes.White
                : new SolidColorBrush(Palette.Pal(Color.FromRgb(0x6A, 0x62, 0x86)));
        }
    }
}