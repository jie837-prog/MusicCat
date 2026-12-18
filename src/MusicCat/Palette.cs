using System;
using System.Windows.Media;

namespace MusicCat;

/// <summary>
/// 主题色板。深色主题原样返回，浅色主题把颜色按 HSV 亮度翻转：
/// 纯黑剪影变纯白、深色玻璃变白玻璃、亮白高光变深色描边，彩色（霓虹/强调色）保持色相只压亮度。
/// 这样整套自绘界面只需要一个入口，不必为每处颜色写两套分支。
/// </summary>
public static class Palette
{
    /// <summary>当前是否浅色主题。由 ThemeManager 在主题变化时写入。</summary>
    public static bool Light { get; set; }

    /// <summary>把深色主题下的颜色换算成当前主题该用的颜色（保留 alpha）。</summary>
    public static Color Pal(Color c)
    {
        return Light ? Flip(c) : c;
    }

    /// <summary>便捷重载：按 RGB 直接给出主题色。</summary>
    public static Color Pal(byte r, byte g, byte b)
    {
        return Pal(Color.FromRgb(r, g, b));
    }

    /// <summary>便捷重载：带 alpha 的主题色。</summary>
    public static Color Pal(byte a, byte r, byte g, byte b)
    {
        return Pal(Color.FromArgb(a, r, g, b));
    }

    /// <summary>亮度翻转本体，alpha 不参与运算。</summary>
    public static Color Flip(Color c)
    {
        RgbToHsl(c.R, c.G, c.B, out double h, out double s, out double l);

        // 高饱和彩色（荧光绿眼睛、霓虹灯带、粉色鼻头）原样保留：
        // 白色主题只把"黑"的部分变白，彩色的东西不参与翻转。
        // 用 RGB 色差判断而不是 HSL 饱和度——近白色的淡紫（如 0xF3EFFF）
        // 在 HSL 里饱和度很高，会被误判成彩色而不翻转。
        double chroma = (Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B))) / 255.0;
        if (chroma >= 0.25 && l >= 0.42) return c;

        double nl;
        if (l <= 0.35)
        {
            // 深色底：不做"反相紫"，直接压成近白，只留一丝原色相。
            // 按原始亮度拉开 0.86~1.0 的层次，白猫和白台面才不会糊成一片。
            nl = 0.86 + (0.35 - l) * 0.4;
            s *= 0.08;
        }
        else if (s < 0.20)
        {
            // 中高明度中性色：亮度反相，落在 0.06 ~ 0.62
            nl = 0.06 + (1.0 - l) * 0.60;
        }
        else
        {
            // 彩色：保留色相，把亮度压进 0.30 ~ 0.65，保证在浅色底上读得清
            nl = 0.30 + (1.0 - l) * 0.35;
        }

        if (nl < 0.0) nl = 0.0;
        if (nl > 1.0) nl = 1.0;

        HslToRgb(h, s, nl, out byte r, out byte g, out byte b);
        return Color.FromArgb(c.A, r, g, b);
    }

    private static void RgbToHsl(byte r8, byte g8, byte b8, out double h, out double s, out double l)
    {
        double r = r8 / 255.0, g = g8 / 255.0, b = b8 / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double d = max - min;

        l = (max + min) / 2.0;

        if (d < 1e-6)
        {
            h = 0;
            s = 0;
            return;
        }

        s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);

        if (max == r) h = ((g - b) / d + (g < b ? 6 : 0)) / 6.0;
        else if (max == g) h = ((b - r) / d + 2) / 6.0;
        else h = ((r - g) / d + 4) / 6.0;
    }

    private static void HslToRgb(double h, double s, double l, out byte r8, out byte g8, out byte b8)
    {
        double r, g, b;
        if (s < 1e-6)
        {
            r = g = b = l;
        }
        else
        {
            double q = l < 0.5 ? l * (1 + s) : l + s - l * s;
            double p = 2 * l - q;
            r = Hue2Rgb(p, q, h + 1.0 / 3.0);
            g = Hue2Rgb(p, q, h);
            b = Hue2Rgb(p, q, h - 1.0 / 3.0);
        }

        r8 = (byte)Math.Round(Clamp01(r) * 255);
        g8 = (byte)Math.Round(Clamp01(g) * 255);
        b8 = (byte)Math.Round(Clamp01(b) * 255);
    }

    private static double Hue2Rgb(double p, double q, double t)
    {
        if (t < 0) t += 1;
        if (t > 1) t -= 1;
        if (t < 1.0 / 6.0) return p + (q - p) * 6 * t;
        if (t < 1.0 / 2.0) return q;
        if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6;
        return p;
    }

    private static double Clamp01(double v) => v < 0 ? 0 : (v > 1 ? 1 : v);
}
