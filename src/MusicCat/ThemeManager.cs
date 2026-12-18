using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace MusicCat;

/// <summary>晴天 / 深色，始终跟随 Windows 的应用主题模式。</summary>
public static class ThemeManager
{
    public static bool IsLight { get; private set; }

    /// <summary>主题变化时触发，窗口用它刷新 DWM 底色与自绘控件。</summary>
    public static event Action? Changed;

    public static uint Tint => IsLight ? 0xF4F7FCu : 0x0A0F1Cu;
    public static byte TintAlpha => 200;

    /// <summary>读一次注册表并刷新状态，变化了才通知界面。</summary>
    public static void Refresh()
    {
        bool light = SystemUsesLight();
        if (light == IsLight) return;
        IsLight = light;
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