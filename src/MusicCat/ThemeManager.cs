using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace MusicCat;

/// <summary>界面明暗：跟随系统 / 强制深色 / 强制浅色。</summary>
public enum CatTheme
{
    System = 0,
    Dark = 1,
    Light = 2
}

/// <summary>
/// 主题总管。支持"跟随系统 / 深色 / 白色"三种模式：
/// 跟随系统时读注册表，另外两种直接锁定，不再被系统设置改动。
/// </summary>
public static class ThemeManager
{
    /// <summary>当前模式，由 App 启动时从配置里灌进来。</summary>
    public static CatTheme Mode { get; private set; } = CatTheme.System;

    /// <summary>是否浅色主题。跟随系统时要现场读注册表，保证插拔显示器/改系统设置后立刻正确。</summary>
    public static bool IsLight => Mode switch
    {
        CatTheme.Light => true,
        CatTheme.Dark => false,
        _ => SystemUsesLight()
    };

    /// <summary>主题变化时触发，窗口用它刷新 DWM 底色与自绘控件。</summary>
    public static event Action? Changed;

    public static uint Tint => IsLight ? 0xF4F7FCu : 0x0A0F1Cu;
    public static byte TintAlpha => 200;

    /// <summary>切换模式并广播；由设置页调用。</summary>
    public static void Apply(CatTheme mode)
    {
        Mode = mode;
        Palette.Light = IsLight;
        try { Changed?.Invoke(); } catch { }
    }

    /// <summary>跟随系统模式下重新读一次注册表，状态变了才通知界面。</summary>
    public static void Refresh()
    {
        if (Mode != CatTheme.System) return;

        bool light = SystemUsesLight();
        if (light == Palette.Light) return;

        Palette.Light = light;
        try { Changed?.Invoke(); } catch { }
    }

    /// <summary>读注册表判断 Windows 当前是不是浅色应用模式。</summary>
    public static bool SystemUsesLight()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            object? value = key?.GetValue("AppsUseLightTheme");
            return value is int i && i == 1;
        }
        catch
        {
            return false;
        }
    }
}
