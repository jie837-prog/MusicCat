using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MusicCat;

/// <summary>
/// DWM 毛玻璃（Acrylic / Mica）+ Win11 圆角 + 窗口区域裁圆。
/// Win11 走 DWMWA_SYSTEMBACKDROP_TYPE（Transient = Acrylic）；
/// Win10 回退到 SetWindowCompositionAttribute 的 ACCENT_ENABLE_ACRYLICBLURBEHIND。
/// </summary>
internal static class AcrylicWindow
{
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;
    private const int DWMWCP_ROUND = 2;
    private const int DWMSBT_TRANSIENTWINDOW = 3;

    private enum AccentState
    {
        AccentDisabled = 0,
        AccentEnableGradient = 1,
        AccentEnableTransparentGradient = 2,
        AccentEnableBlurBehind = 3,
        AccentEnableAcrylicBlurBehind = 4,
        AccentEnableHostBackdrop = 5
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public int GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);
    private const int WCA_ACCENT_POLICY = 19;

    public static void Enable(Window window, uint tint, byte tintAlpha)
        => Enable(window, tint, tintAlpha, dark: true);

    public static void Enable(Window window, uint tint, byte tintAlpha, bool dark)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        try
        {
            int darkMode = dark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

            int corner = DWMWCP_ROUND;
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));

            if (Environment.OSVersion.Version.Build >= 22000)
            {
                int backdrop = DWMSBT_TRANSIENTWINDOW;
                DwmSetWindowAttribute(hwnd, DWMWA_SYSTEMBACKDROP_TYPE, ref backdrop, sizeof(int));
                // Win11 的 SystemBackdrop 在「无边框 + WindowChrome」组合下经常不生效，
                // 再叠一层 accent acrylic 兜底，保证背景是真的被糊掉，而不是直接透出桌面。
                ApplyAccent(hwnd, tint, tintAlpha);
            }
            else
            {
                ApplyAccent(hwnd, tint, tintAlpha);
            }
        }
        catch
        {
            // 任何 DWM 失败都不影响功能，退回普通半透明背景。
        }
    }

    private static void ApplyAccent(IntPtr hwnd, uint tint, byte alpha)
    {
        var policy = new AccentPolicy
        {
            AccentState = (int)AccentState.AccentEnableAcrylicBlurBehind,
            AccentFlags = 2,
            // GradientColor 是 ABGR
            GradientColor = (alpha << 24) | ((int)(tint & 0xFF) << 16) | ((int)((tint >> 8) & 0xFF) << 8) | (int)((tint >> 16) & 0xFF),
            AnimationId = 0
        };

        int size = Marshal.SizeOf<AccentPolicy>();
        IntPtr ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(policy, ptr, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = WCA_ACCENT_POLICY,
                Data = ptr,
                SizeOfData = size
            };
            SetWindowCompositionAttribute(hwnd, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    private static void ClearAccent(IntPtr hwnd)
    {
        var policy = new AccentPolicy { AccentState = (int)AccentState.AccentDisabled };
        int size = Marshal.SizeOf<AccentPolicy>();
        IntPtr ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(policy, ptr, false);
            var data = new WindowCompositionAttributeData { Attribute = WCA_ACCENT_POLICY, Data = ptr, SizeOfData = size };
            SetWindowCompositionAttribute(hwnd, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    /// <summary>深色标题栏/边框，避免系统在浅色主题下给无边框窗口描一圈白边。</summary>
    public static void UseDarkFrame(Window window) => UseDarkFrame(window, dark: true);

    public static void UseDarkFrame(Window window, bool dark)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        try
        {
            int value = dark ? 1 : 0;
            DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref value, sizeof(int));
        }
        catch
        {
        }
    }
}