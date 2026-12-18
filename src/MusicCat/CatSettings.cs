using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MusicCat;

/// <summary>三种质感：深色磨砂 / 透明玻璃 / 果冻。</summary>
public enum CatSkin
{
    Dark = 0,
    Glass = 1,
    Jelly = 2
}

/// <summary>挂件的三种形态：完整、只剩小猫、只剩一条进度。</summary>
public enum CatCollapse
{
    Full = 0,
    CatOnly = 1,
    BarOnly = 2
}

/// <summary>界面语言：简体中文 / English。</summary>
public enum CatLanguage
{
    Zh = 0,
    En = 1
}

public sealed class MirrorSpot
{
    public double Left { get; set; } = double.NaN;
    public double Top { get; set; } = double.NaN;
}

/// <summary>
/// Music Cat 的独立配置，落在 %APPDATA%\FrameLab\MusicCat\settings.json。
/// 与 Frame HUD 完全分离，互不读取。
/// </summary>
public sealed class CatSettings
{
    /// <summary>是否在桌面上显示。</summary>
    public bool Enabled { get; set; }

    /// <summary>整体缩放 0.70 – 2.00，等价于"挂件大小"。</summary>
    public double Scale { get; set; } = 1.0;

    /// <summary>不透明度 0.40 – 1.00。</summary>
    public double Opacity { get; set; } = 1.0;

    /// <summary>质感。</summary>
    public CatSkin Skin { get; set; } = CatSkin.Dark;

    /// <summary>界面主题：跟随系统 / 深色 / 白色。</summary>
    public CatTheme Theme { get; set; } = CatTheme.System;

    /// <summary>界面语言：中文 / English。</summary>
    public CatLanguage Language { get; set; } = CatLanguage.Zh;

    /// <summary>锁定后禁用拖拽与缩放，防误触。</summary>
    public bool Locked { get; set; }

    public double Left { get; set; } = double.NaN;
    public double Top { get; set; } = double.NaN;

    /// <summary>歌词区是否显示。</summary>
    public bool ShowLyrics { get; set; } = true;

    /// <summary>底部切桌键是否显示。</summary>
    public bool ShowDeskKeys { get; set; } = true;

    /// <summary>进度条是否显示。</summary>
    public bool ShowProgress { get; set; } = true;

    /// <summary>始终置顶。</summary>
    public bool AlwaysOnTop { get; set; } = true;

    /// <summary>节拍灵敏度 0.40 – 2.50。</summary>
    public double Sensitivity { get; set; } = 1.0;

    /// <summary>本地找不到歌词时是否联网补一份（失败静默）。</summary>
    public bool OnlineLyrics { get; set; } = true;

    public CatCollapse Collapse { get; set; } = CatCollapse.Full;

    /// <summary>省电模式：停掉粒子、眨眼、转盘旋转、猫身跳动和猫爪，只留进度与歌词。</summary>
    public bool PowerSaver { get; set; }

    /// <summary>全局置顶热键的修饰键（Win32 MOD_*），默认 Alt + Shift。</summary>
    public uint HotkeyMod { get; set; } = 0x0001 | 0x0004;

    /// <summary>全局置顶热键的主键（Win32 虚拟键码），默认 M。</summary>
    public uint HotkeyKey { get; set; } = 0x4D;

    /// <summary>多屏镜像的窗口位置，最多 5 个。</summary>
    public List<MirrorSpot> Mirrors { get; set; } = new();

    /// <summary>上次缓存歌词用的曲目，避免同一首歌反复请求。</summary>
    public string LastLyricKey { get; set; } = "";

    /// <summary>设置窗口上次的位置。</summary>
    public double SettingsLeft { get; set; } = double.NaN;
    public double SettingsTop { get; set; } = double.NaN;

    /// <summary>首次运行引导是否已看过。</summary>
    public bool SeenIntro { get; set; }
}

public static class CatSettingsStore
{
    private static readonly string Dir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FrameLab", "MusicCat");

    private static readonly string FilePath = Path.Combine(Dir, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
    };

    public static string Directory => Dir;

    public static bool Exists => File.Exists(FilePath);

    public static CatSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new CatSettings();
            string json = File.ReadAllText(FilePath);
            var parsed = JsonSerializer.Deserialize<CatSettings>(json, JsonOptions) ?? new CatSettings();
            // 旧版本双击会在“完整 / 只剩猫 / 只剩进度条”之间循环，切到 BarOnly 后状态被写进配置，
            // 重启也只剩一根进度条。加载时直接把这个值洗掉，任何情况都回到完整形态。
            if (parsed.Collapse != CatCollapse.Full)
            {
                parsed.Collapse = CatCollapse.Full;
                Save(parsed);
            }
            // 镜像最多 5 个，旧配置或手改超了就截断，避免开出第 6 个窗口。
            parsed.Mirrors ??= new List<MirrorSpot>();
            if (parsed.Mirrors.Count > 5)
                parsed.Mirrors.RemoveRange(5, parsed.Mirrors.Count - 5);
            return parsed;
        }
        catch
        {
            return new CatSettings();
        }
    }

    public static void Save(CatSettings settings)
    {
        try
        {
            System.IO.Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, JsonOptions));
        }
        catch
        {
        }
    }

    public static string LyricsDir
    {
        get
        {
            string dir = Path.Combine(Dir, "lyrics");
            try { System.IO.Directory.CreateDirectory(dir); } catch { }
            return dir;
        }
    }
}
