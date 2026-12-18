using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace MusicCat;

/// <summary>
/// 独立的更新日志小窗。设置里点「更新日志」才弹出来，不占设置页空间。
/// </summary>
public sealed class ChangelogWindow : Window
{
    private const double W = 432;
    private const double H = 546;

    private static Color TextMain => Palette.Pal(Color.FromRgb(0xF3, 0xEF, 0xFF));
    private static Color TextSoft => Palette.Pal(Color.FromRgb(0x9E, 0x94, 0xBE));
    private static Color Accent => Palette.Pal(Color.FromRgb(0x6D, 0x4A, 0xE0));
    private static Color Accent2 => Palette.Pal(Color.FromRgb(0x22, 0xD3, 0xEE));

    public static ChangelogWindow? Current { get; private set; }

    public ChangelogWindow()
    {
        Title = UiText.ChangelogTitle;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = null;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        Width = W;
        Height = H;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI");
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        UseLayoutRounding = true;

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
        };

        Content = Build();

        Closed += (_, _) =>
        {
            if (ReferenceEquals(Current, this)) Current = null;
        };
    }

    public static void ShowOrFocus()
    {
        if (Current == null)
        {
            Current = new ChangelogWindow();
            Current.Show();
            return;
        }
        Current.Show();
        Current.Activate();
    }

    private FrameworkElement Build()
    {
        var root = new Border
        {
            CornerRadius = new CornerRadius(18),
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x38, 0xA7, 0x8B, 0xFA))),
            Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0xF6, 0x0C, 0x0A, 0x16))),
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 26,
                ShadowDepth = 6,
                Opacity = 0.55
            }
        };

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // ---- 标题栏 ----
        var bar = new Grid { Height = 52, Margin = new Thickness(18, 0, 12, 0) };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var dot = new Border
        {
            Width = 24,
            Height = 24,
            CornerRadius = new CornerRadius(8),
            VerticalAlignment = VerticalAlignment.Center,
            Background = new LinearGradientBrush(Accent, Accent2, new Point(0, 0), new Point(1, 1)),
            Child = new TextBlock
            {
                Text = "\u221E",
                FontSize = 12,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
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
            Text = UiText.ChangelogHeading,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(TextMain)
        });
        titles.Children.Add(new TextBlock
        {
            Text = string.Format(UiText.CurrentVersion, UpdateService.Current),
            FontSize = 9.5,
            Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x7B, 0x72, 0x9C))),
            Margin = new Thickness(0, 1, 0, 0)
        });
        Grid.SetColumn(titles, 1);
        bar.Children.Add(titles);

        var close = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(9),
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.Hand,
            Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF))),
            Child = new TextBlock
            {
                Text = "\u2715",
                FontSize = 11,
                Foreground = new SolidColorBrush(TextSoft),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        close.MouseEnter += (_, _) => close.Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x3A, 0xE0, 0x4A, 0x6D)));
        close.MouseLeave += (_, _) => close.Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF)));
        close.PreviewMouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            Close();
        };
        Grid.SetColumn(close, 2);
        bar.Children.Add(close);

        bar.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ChangedButton != MouseButton.Left) return;
            try { DragMove(); } catch { }
        };

        grid.Children.Add(bar);

        // ---- 列表 ----
        var list = new StackPanel { Margin = new Thickness(18, 2, 14, 8) };

        foreach (var entry in UpdateService.Changelog)
        {
            bool newest = entry.Version == UpdateService.Current;

            var card = new Border
            {
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(13, 11, 13, 12),
                Margin = new Thickness(0, 0, 0, 9),
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(newest
                    ? Palette.Pal(Color.FromArgb(0x50, 0x9A, 0x7C, 0xFF))
                    : Palette.Pal(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF))),
                Background = new SolidColorBrush(newest
                    ? Palette.Pal(Color.FromArgb(0x1E, 0x6D, 0x4A, 0xE0))
                    : Palette.Pal(Color.FromArgb(0x0C, 0xFF, 0xFF, 0xFF)))
            };

            var stack = new StackPanel();

            var head = new StackPanel { Orientation = Orientation.Horizontal };
            head.Children.Add(new TextBlock
            {
                Text = "v" + entry.Version,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(newest ? Palette.Pal(Color.FromRgb(0xC9, 0xB6, 0xFF)) : TextMain)
            });
            head.Children.Add(new TextBlock
            {
                Text = entry.Date,
                FontSize = 9.5,
                Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x74, 0x6B, 0x92))),
                Margin = new Thickness(8, 2, 0, 0)
            });
            if (newest)
            {
                head.Children.Add(new Border
                {
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(5, 1, 5, 1),
                    Margin = new Thickness(8, 1, 0, 0),
                    Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x40, 0x5C, 0xFF, 0xB0))),
                    Child = new TextBlock
                    {
                        Text = UiText.CurrentBadge,
                        FontSize = 8.5,
                        Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x9C, 0xFF, 0xD0)))
                    }
                });
            }
            stack.Children.Add(head);

            foreach (string note in entry.Notes)
            {
                stack.Children.Add(new TextBlock
                {
                    Text = "\u00b7 " + note,
                    FontSize = 10.5,
                    LineHeight = 17,
                    Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0x9C, 0x93, 0xC4))),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 5, 0, 0)
                });
            }

            card.Child = stack;
            list.Children.Add(card);
        }

        var scroller = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = list
        };
        Grid.SetRow(scroller, 1);
        grid.Children.Add(scroller);

        // ---- 底部 ----
        var footer = new Border
        {
            Padding = new Thickness(18, 8, 18, 12),
            BorderThickness = new Thickness(0, 1, 0, 0),
            BorderBrush = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x1E, 0xFF, 0xFF, 0xFF)))
        };

        var row = new Grid();
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        row.Children.Add(Action(UiText.OpenDownload, () => SettingsWindow.OpenUrlStatic(UpdateService.SiteUrl)));
        var done = Action(UiText.Done, Close);
        Grid.SetColumn(done, 1);
        row.Children.Add(done);

        footer.Child = row;
        Grid.SetRow(footer, 2);
        grid.Children.Add(footer);

        root.Child = grid;
        return root;
    }

    private static Border Action(string text, System.Action action)
    {
        var bd = new Border
        {
            Height = 30,
            Padding = new Thickness(14, 0, 14, 0),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 0, 6, 0),
            Cursor = Cursors.Hand,
            Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF))),
            Child = new TextBlock
            {
                Text = text,
                FontSize = 10,
                Foreground = new SolidColorBrush(Palette.Pal(Color.FromRgb(0xC9, 0xBF, 0xE6))),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        bd.MouseEnter += (_, _) => bd.Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x4A, 0x6D, 0x4A, 0xE0)));
        bd.MouseLeave += (_, _) => bd.Background = new SolidColorBrush(Palette.Pal(Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF)));
        bd.MouseLeftButtonUp += (_, e) => { e.Handled = true; action(); };
        bd.MouseLeftButtonDown += (_, e) => e.Handled = true;
        return bd;
    }
}
