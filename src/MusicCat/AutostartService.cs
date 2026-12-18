using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace MusicCat;

/// <summary>
/// 开机自启：写 HKCU\...\Run，不需要管理员权限，也不会在系统里留服务。
/// </summary>
public static class AutostartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "MusicCat";

    public static string ExecutablePath =>
        Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "MusicCat.exe");

    public static bool IsEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) is string value && value.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    public static bool SetEnabled(bool enabled)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
            if (enabled)
            {
                key.SetValue(ValueName, $"\"{ExecutablePath}\"", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            return false;
        }
    }

    /// <summary>升级换了安装路径时，把旧的 exe 路径对齐到当前进程。</summary>
    public static bool SyncFromRegistry()
    {
        bool actual = IsEnabled();
        if (!actual) return false;

        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            if (key?.GetValue(ValueName) is string value)
            {
                string current = value.Trim('"');
                if (!string.Equals(current, ExecutablePath, StringComparison.OrdinalIgnoreCase))
                    key.SetValue(ValueName, $"\"{ExecutablePath}\"", RegistryValueKind.String);
            }
        }
        catch
        {
        }
        return true;
    }
}