using System;

namespace MusicCat;

/// <summary>
/// 界面文案表。切换语言时只需要重建窗口，所有文本会随 <see cref="Lang"/> 实时取新值。
/// 中文是原稿，英文按同一语义逐条对应，不留机翻腔。
/// </summary>
public static class UiText
{
    public static CatLanguage Lang { get; set; } = CatLanguage.Zh;

    public static bool En => Lang == CatLanguage.En;

    private static string T(string zh, string en) => En ? en : zh;

    // ---------- 通用 ----------
    public static string AppName => T("Music Cat · 桌面打碟猫", "Music Cat");
    public static string Brand => T("桌面打碟猫 · 极帧社 FrameLab FY", "Desktop DJ Cat · FrameLab FY");
    public static string Done => T("完成", "Done");
    public static string Delete => T("删除", "Remove");
    public static string Refresh => T("刷新", "Refresh");

    // ---------- 设置窗骨架 ----------
    public static string SettingsTitle => T("Music Cat 设置", "Music Cat Settings");
    public static string NavGeneral => T("通用", "General");
    public static string NavAppearance => T("外观", "Appearance");
    public static string NavFeatures => T("功能", "Features");
    public static string NavAbout => T("关于", "About");

    // ---------- 通用页 ----------
    public static string CardSize => T("尺寸与不透明度", "Size & Opacity");
    public static string RowWidgetSize => T("挂件大小", "Widget size");
    public static string RowOpacity => T("不透明度", "Opacity");
    public static string CardBehavior => T("行为", "Behavior");
    public static string AlwaysOnTop => T("始终置顶", "Always on top");
    public static string LockPosition => T("锁定位置与大小", "Lock position & size");
    public static string Autostart => T("开机自动启动", "Launch at startup");

    // ---------- 外观页 ----------
    public static string CardTheme => T("主题", "Theme");
    public static string ThemeSystem => T("跟随系统", "System");
    public static string ThemeDark => T("深色", "Dark");
    public static string ThemeLight => T("白色", "Light");
    public static string CardLanguage => T("语言", "Language");
    public static string LangZh => T("中文", "中文");
    public static string LangEn => T("English", "English");
    public static string CardSkin => T("质感", "Finish");
    public static string SkinDark => T("深色磨砂", "Dark frosted");
    public static string SkinGlass => T("透明玻璃", "Clear glass");
    public static string SkinJelly => T("果冻", "Jelly");
    public static string CardContent => T("显示内容", "What to show");
    public static string ShowLyrics => T("滚动歌词", "Scrolling lyrics");
    public static string ShowProgress => T("播放进度条", "Progress bar");

    // ---------- 功能页 ----------
    public static string CardBeat => T("音乐与节拍", "Music & Beat");
    public static string OnlineLyrics => T("在线歌词", "Online lyrics");
    public static string RowSensitivity => T("节拍灵敏度", "Beat sensitivity");
    public static string RowVolume => T("系统音量", "System volume");
    public static string CardMode => T("运行模式", "Run mode");
    public static string ModePerformance => T("性能模式", "Performance");
    public static string ModeSaver => T("省电模式", "Power saver");
    public static string SaverHint => T(
        "省电模式：去掉背后粒子，猫不眨眼、转盘不转、身体不跳、爪子不按，只保留进度条和歌词在动。适合低配电脑。",
        "Power saver: particles off, no blinking, platters stop, no body bounce and no paw taps — only the progress bar and lyrics keep moving. Made for low-end machines.");
    public static string CardHotkey => T("快捷键", "Hotkey");
    public static string RowTopmostHotkey => T("置顶开关", "Always-on-top toggle");
    public static string HotkeyHint => T(
        "点按钮后直接按下组合键即可改键，Esc 取消。默认 Alt + Shift + M。",
        "Click the button, then press the key combination to rebind. Esc cancels. Default is Alt + Shift + M.");
    public static string PressHotkey => T("请按下组合键…", "Press the keys…");
    public static string CardMirror => T("多屏镜像", "Multi-monitor mirrors");
    public static string AddMirror => T("添加镜像", "Add mirror");
    public static string RemoveAllMirrors => T("移除全部镜像", "Remove all mirrors");
    public static string MirrorHint => T(
        "最多 5 个。镜像和主挂件放同一首歌、同一进度，只是各自摆在一块屏上。",
        "Up to 5. Mirrors play the same track at the same position — they just sit on different screens.");
    public static string MirrorCount => T("已添加 {0} / 5", "{0} of 5 added");
    public static string NoMirror => T(
        "还没有镜像。点“添加镜像”会在另一块显示器上开一只同步的打碟猫。",
        "No mirrors yet. Click \"Add mirror\" to open a synced cat on another display.");
    public static string PrimaryScreen => T("主屏", "Primary");
    public static string ScreenN => T("显示器 {0}", "Display {0}");
    public static string MirrorRow => T("镜像 {0} · {1}", "Mirror {0} · {1}");

    // ---------- 关于页 ----------
    public static string CardOps => T("快捷操作", "Quick actions");
    public static string ReloadLyrics => T("重载歌词", "Reload lyrics");
    public static string ResetPosition => T("重置位置", "Reset position");
    public static string LyricsFolder => T("歌词文件夹", "Lyrics folder");
    public static string LogFolder => T("日志文件夹", "Log folder");
    public static string OpsHint => T(
        "提示：滚轮可直接缩放，只有抓到猫身或台面才会拖动；锁定后两者都停用。",
        "Tip: the scroll wheel scales the widget; dragging only works on the cat body or the deck. Both are disabled while locked.");
    public static string CardLog => T("实时日志", "Live log");
    public static string OpenLogFolder => T("打开日志文件夹", "Open log folder");
    public static string NoLog => T("暂无日志", "No log yet");
    public static string LogReadFail => T("日志读取失败", "Failed to read the log");
    public static string CardLinks => T("链接", "Links");
    public static string OpenSite => T("打开官网", "Open website");
    public static string OpenLyricsFolder => T("打开歌词文件夹", "Open lyrics folder");
    public static string CardUpdate => T("版本更新", "Updates");
    public static string CurrentVersion => T("当前版本 {0}", "Current version {0}");
    public static string CheckUpdate => T("检查更新", "Check for updates");
    public static string OpenDownload => T("打开下载页", "Open download page");
    public static string Checking => T("正在检查更新…", "Checking for updates…");
    public static string UpdateUnreachable => T(
        "连不上更新服务器，请点“打开下载页”手动获取最新版。",
        "Cannot reach the update server. Use \"Open download page\" to get the latest version manually.");
    public static string UpdateAvailable => T("发现新版本 {0}，点“打开下载页”获取。", "Version {0} is available — use \"Open download page\".");
    public static string UpToDate => T("已是最新版本 {0}。", "You are on the latest version, {0}.");
    public static string CardChangelog => T("更新日志", "Changelog");
    public static string ViewHistory => T("查看历史更新日志", "View full changelog");
    public static string ChangelogHint => T(
        "历史版本的所有更新内容都在弹窗里，不再占设置页面空间。",
        "The full history opens in its own popup so it never eats space here.");
    public static string CardVersion => T("版本", "Version");
    public static string Author => "极帧社 FrameLab FY";
    public static string BackToDefault => T("回到默认位置", "Back to default position");
    public static string QuitApp => T("退出 Music Cat", "Quit Music Cat");

    // ---------- 更新日志窗 ----------
    public static string ChangelogTitle => T("Music Cat 更新日志", "Music Cat Changelog");
    public static string ChangelogHeading => T("更新日志", "Changelog");
    public static string CurrentBadge => T("当前", "current");

    // ---------- 托盘 ----------
    public static string MenuShow => T("显示 / 隐藏", "Show / hide");
    public static string MenuSettings => T("设置…", "Settings…");
    public static string MenuLock => T("锁定", "Lock");
    public static string MenuAutostart => T("开机自启", "Run at startup");
    public static string MenuExit => T("退出", "Exit");
    public static string TrayTip => T("Music Cat · 桌面打碟猫", "Music Cat");
}
