using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace MusicCat;

/// <summary>
/// 桌面打碟猫的自绘层：黑猫 + 专业 DJ 控制器，全部画在 300×200 的逻辑坐标里。
/// 不画任何底板，窗口是分层的，画不到的地方就是壁纸。
/// 所有动作都吃 BeatEngine 的 level / pulse，不用 Storyboard。
/// </summary>
public sealed class DjCatView : FrameworkElement
{
    private const double W = 300;
    private const double H = 220;

    private readonly BeatEngine _beat;

    private double _time;
    private double _spin;
    private double _spinSpeed;
    private double _arm;
    private double _armDir;
    private int _tapPad = -1;
    private int _tapBtn = -1;
    private double _tapWait = 4.5;
    private double _blinkWait = 3;
    private double _blink = 1;
    private double[] _padGlow = new double[8];

    // 猫
    private static Color FurDeep => Palette.Pal(Color.FromRgb(0x09, 0x09, 0x0C));
    private static Color FurMid => Palette.Pal(Color.FromRgb(0x0D, 0x0D, 0x11));
    private static Color FurLight => Palette.Pal(Color.FromRgb(0x16, 0x16, 0x1C));
    private static Color FurRim => Palette.Pal(Color.FromRgb(0x36, 0x36, 0x42));
    private static Color EarInner => Palette.Pal(Color.FromRgb(0xB8, 0x3F, 0x6B));
    private static Color EyeGlow => Palette.Pal(Color.FromRgb(0xE8, 0xFF, 0x38));
    private static Color NosePink => Palette.Pal(Color.FromRgb(0xD9, 0x6B, 0x93));

    // 霓虹
    private static Color Cyan => Palette.Pal(Color.FromRgb(0x2B, 0xE6, 0xF0));
    private static Color Violet => Palette.Pal(Color.FromRgb(0x8B, 0x6C, 0xFF));
    private static Color Pink => Palette.Pal(Color.FromRgb(0xFF, 0x63, 0xB0));
    private static Color Amber => Palette.Pal(Color.FromRgb(0xFF, 0xC4, 0x4D));
    private static Color Mint => Palette.Pal(Color.FromRgb(0x5C, 0xFF, 0xB0));

    // 每帧都在重绘，画刷必须复用，否则 30fps 就是每秒上千个新对象
    private static readonly Dictionary<uint, SolidColorBrush> BrushCache = new();

    private static bool _lightMode;

    /// <summary>
    /// 白色主题开关。打开后所有绘制颜色统一走 Palette.Flip：
    /// 黑猫变白猫、深色台面变白台面、亮白高光变深色描边，彩色霓虹保留色相。
    /// </summary>
    public static bool LightMode
    {
        get => _lightMode;
        set
        {
            if (_lightMode == value) return;
            _lightMode = value;
            BrushCache.Clear();
        }
    }

    private static SolidColorBrush B(Color c)
    {
        uint k = ((uint)c.A << 24) | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;
        if (BrushCache.TryGetValue(k, out var cached)) return cached;

        var brush = new SolidColorBrush(c);
        brush.Freeze();
        BrushCache[k] = brush;
        return brush;
    }

    public DjCatView(BeatEngine beat)
    {
        _beat = beat;
        IsHitTestVisible = false;
        SnapsToDevicePixels = false;
    }

    public bool Light { get; set; }
    public bool Playing { get; set; }

    /// <summary>省电模式：冻结整个自绘层，只画一帧静止画面，不再重绘。</summary>
    public bool Saver { get; set; }

    private bool _saverFrame;

    private float BeatPulse => Saver ? 0f : _beat.Pulse;
    private float BeatLevel => Saver ? 0f : _beat.Level;

    /// <summary>点了播放/暂停时，猫爪去按右盘上对应的那颗键。</summary>
    public void PokeButton(bool playing)
    {
        _tapBtn = playing ? 1 : 0;
        _tapPad = -1;
        _armDir = 1;
    }
    public void PokeArm()
    {
        _armDir = 1;
        _tapPad = Random.Shared.Next(8);
        _tapBtn = -1;
    }
    /// <summary>只有落在猫身/打碟台这些实体图形上才算命中，透明区域不响应拖动。</summary>
    public bool HitShape(Point p)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 4 || h < 4) return false;
        double x = p.X, y = p.Y;


        if (x >= 9 && x <= 291 && y >= 117 && y <= 217) return true;
        
        if (InEllipse(x, y, 150, 86, 42, 36)) return true;
        if (InEllipse(x, y, 150, 40 - HeadBob(), 45, 41)) return true;
        return false;
    }

    private static bool InEllipse(double x, double y, double cx, double cy, double rx, double ry)
    {
        double dx = (x - cx) / rx, dy = (y - cy) / ry;
        return dx * dx + dy * dy <= 1.0;
    }


    public void Advance(double dt)
    {
        if (dt <= 0) return;
        if (dt > 0.2) dt = 0.2;

        if (Saver)
        {
            // 省电模式：眨眼复位、爪子归位、转盘停转、打击垫回到常亮，
            // 然后只画一帧静止画面就不再重绘，CPU / GPU 占用直接掉下来。
            if (_saverFrame) return;
            _saverFrame = true;
            _blink = 1;
            _arm = 0;
            _armDir = 0;
            _spinSpeed = 0;
            for (int i = 0; i < _padGlow.Length; i++) _padGlow[i] = 0;
            InvalidateVisual();
            return;
        }
        _saverFrame = false;

        _time += dt;

        float level = BeatLevel;
        float pulse = BeatPulse;

        double target = Playing ? 150 + level * 200 + pulse * 80 : 0;
        _spinSpeed += (target - _spinSpeed) * Math.Min(1, dt * 3.2);
        if (_spinSpeed < 1) _spinSpeed = 0;
        _spin = (_spin + _spinSpeed * dt) % 360;

        if (_armDir > 0)
        {
            _arm += dt * 5.2;
            if (_arm >= 1) { _arm = 1; _armDir = -1; }
        }
        else if (_armDir < 0)
        {
            _arm -= dt * 4.0;
            if (_arm <= 0) { _arm = 0; _armDir = 0; }
        }

        _blinkWait -= dt;
        if (_blinkWait <= 0)
        {
            _blink = Math.Max(0, _blink - dt * 9);
            if (_blink <= 0.02)
            {
                _blink = 1;
                _blinkWait = 3.2 + Random.Shared.NextDouble() * 4.5;
            }
        }

        // 放歌时猫爪会自己伸过去随机按一颗方形打击垫
        if (Playing)
        {
            _tapWait -= dt;
            if (_tapWait <= 0 && _armDir == 0 && pulse > 0.22)
            {
                PokeArm();
                _tapWait = 5.0 + Random.Shared.NextDouble() * 7.0;
            }
        }
        for (int i = 0; i < _padGlow.Length; i++)
        {
            double kick = pulse * (i % 3 == (int)(_time * 2) % 3 ? 1 : 0.45);
            _padGlow[i] += (kick - _padGlow[i]) * Math.Min(1, dt * 9);
        }

        InvalidateVisual();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        return new Size(W, H);
    }

    protected override void OnRender(DrawingContext dc)
    {
        // 外层 Viewbox 负责缩放，这里严格按 300x220 逻辑坐标 1:1 绘制
        DrawParticles(dc);
        dc.PushTransform(new TranslateTransform(0, -14));
        DrawCatBody(dc);
        dc.Pop();
        DrawDeck(dc);
        dc.PushTransform(new TranslateTransform(0, -14));
        DrawCatHead(dc);
        dc.Pop();
        DrawPaws(dc);
        
    }

    // ---------- 漂浮彩灯 ----------

    private void DrawParticles(DrawingContext dc)
    {
        if (Saver) return;

        float pulse = BeatPulse;

        // 放歌时比原来略多一点（12 → 15），安静时只留几颗，别一直飘着抢注意力。
        int count = Playing ? 15 : 4;
        for (int i = 0; i < count; i++)
        {
            double seed = i * 7.317;
            double bx = 22 + (Math.Sin(seed * 3.1) * 0.5 + 0.5) * 256;
            double drift = (_time * (7 + i % 4 * 3) + i * 43) % 170;
            double by = 196 - drift;
            double x = bx + Math.Sin(_time * 0.8 + seed) * 6;
            double y = by - pulse * (8 + i % 3 * 6);

            double fade = Math.Clamp((196 - y) / 50, 0, 1) * Math.Clamp((y - 4) / 40, 0, 1);
            if (fade <= 0.02) continue;

            Color c = (i % 4) switch
            {
                0 => Cyan,
                1 => Violet,
                2 => Pink,
                _ => Amber
            };

            byte a = (byte)(150 * fade * (0.35 + pulse * 0.65) * (Playing ? 1.0 : 0.45));
            var glow = B(Palette.Pal(Color.FromArgb((byte)(a * 0.22), c.R, c.G, c.B)));
            dc.DrawEllipse(glow, null, new Point(x, y), 5.5, 5.5);

            var dot = B(Palette.Pal(Color.FromArgb(a, c.R, c.G, c.B)));
            dc.DrawEllipse(dot, null, new Point(x, y), 1.4, 1.4);
        }
    }

    // ---------- 猫身 ----------

    private double HeadBob() => BeatPulse * 4.6 + Math.Sin(_time * 1.7) * 1.0;

    private void DrawCatBody(DrawingContext dc)
    {
        float pulse = BeatPulse;
        double lift = pulse * 2.4;

        Color mid = Light ? Palette.Pal(Color.FromRgb(0x3A, 0x34, 0x48)) : FurMid;
        Color deep = Light ? Palette.Pal(Color.FromRgb(0x24, 0x20, 0x30)) : FurDeep;

        var body = new RadialGradientBrush
        {
            GradientOrigin = new Point(0.38, 0.28),
            Center = new Point(0.45, 0.4),
            RadiusX = 0.78,
            RadiusY = 0.78
        };
        body.GradientStops.Add(new GradientStop(FurLight, Light ? 0.6 : 0.0));
        body.GradientStops.Add(new GradientStop(mid, 0.45));
        body.GradientStops.Add(new GradientStop(deep, 1));
        body.Freeze();

        // 尾巴：从机身右下绕出去，末端上卷，整条都露在台子外面
        var tail = new StreamGeometry();
        using (StreamGeometryContext ctx = tail.Open())
        {
            double sway = Math.Sin(_time * 2.0) * 4 + pulse * 4;
            ctx.BeginFigure(new Point(250, 176 - lift), false, false);
            ctx.BezierTo(new Point(291, 194), new Point(293, 148 - sway), new Point(271, 119 - sway * 0.5), true, false);
        }
        tail.Freeze();

        var rimPen = new Pen(new SolidColorBrush(Palette.Pal(Color.FromArgb(Light ? (byte)74 : (byte)118, FurRim.R, FurRim.G, FurRim.B))), 13)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        rimPen.Freeze();
        dc.DrawGeometry(null, rimPen, tail);

        var tailPen = new Pen(body, 9.6)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        tailPen.Freeze();
        dc.DrawGeometry(null, tailPen, tail);

        // 身体：参考图那种上窄下宽的锥形，纯黑剪影
        var torso = new StreamGeometry();
        using (StreamGeometryContext ctx = torso.Open())
        {
            double top = 62 - lift;
            ctx.BeginFigure(new Point(130, top), true, true);
            ctx.BezierTo(new Point(120, top + 22), new Point(113, top + 40), new Point(116, top + 54), true, false);
            ctx.BezierTo(new Point(128, top + 63), new Point(172, top + 63), new Point(184, top + 54), true, false);
            ctx.BezierTo(new Point(187, top + 40), new Point(180, top + 22), new Point(170, top), true, false);
            ctx.BezierTo(new Point(158, top - 5), new Point(142, top - 5), new Point(130, top), true, false);
        }
        torso.Freeze();

        var torsoGlow = B(Palette.Pal(Color.FromArgb(Light ? (byte)16 : (byte)30, FurRim.R, FurRim.G, FurRim.B)));
        var tgPen = new Pen(torsoGlow, 5.5);
        tgPen.Freeze();
        dc.DrawGeometry(null, tgPen, torso);
        dc.DrawGeometry(body, null, torso);
    }

    private void DrawCatHead(DrawingContext dc)
    {
        double bob = HeadBob();
        var c = new Point(150, 54 - bob);
        float pulse = BeatPulse;

        Color mid = Light ? Palette.Pal(Color.FromRgb(0x3A, 0x34, 0x48)) : FurMid;
        var head = new RadialGradientBrush
        {
            GradientOrigin = new Point(0.36, 0.26),
            Center = new Point(0.46, 0.42),
            RadiusX = 0.8,
            RadiusY = 0.8
        };
        head.GradientStops.Add(new GradientStop(FurLight, 0));
        head.GradientStops.Add(new GradientStop(mid, 0.42));
        head.GradientStops.Add(new GradientStop(Light ? Palette.Pal(Color.FromRgb(0x1C, 0x18, 0x26)) : FurDeep, 1));
        head.Freeze();

        var outline = B(Palette.Pal(Color.FromArgb(Light ? (byte)90 : (byte)120, FurRim.R, FurRim.G, FurRim.B)));
        var rim = new Pen(outline, 1.1);
        rim.Freeze();

        // 耳朵
        DrawEar(dc, head, rim, new Point(131, 33 - bob), new Point(117, 9 - bob), new Point(148, 23 - bob));
        DrawEar(dc, head, rim, new Point(169, 33 - bob), new Point(183, 9 - bob), new Point(152, 23 - bob));

        // 头
        dc.DrawEllipse(head, rim, c, 35, 33);

        // 眼睛：荧光黄绿，节拍微眯，偶尔眨眼
        double openY = 8.8 * (1 - pulse * 0.3f) * _blink;
        double openX = 7.4;
        if (openY < 0.9) openY = 0.9;

        var eyeGlow = B(Palette.Pal(Color.FromArgb((byte)(90 + pulse * 90), EyeGlow.R, EyeGlow.G, EyeGlow.B)));
        dc.DrawEllipse(eyeGlow, null, new Point(c.X - 13.5, c.Y), openX + 4.6, openY + 4.2);
        dc.DrawEllipse(eyeGlow, null, new Point(c.X + 13.5, c.Y), openX + 4.6, openY + 4.2);

        var eye = B(EyeGlow);
        dc.DrawEllipse(eye, null, new Point(c.X - 13.5, c.Y), openX, openY);
        dc.DrawEllipse(eye, null, new Point(c.X + 13.5, c.Y), openX, openY);

        // 竖瞳
        if (openY > 2.4)
        {
            var pupil = B(Color.FromRgb(0x0A, 0x0A, 0x0C));
            dc.DrawEllipse(pupil, null, new Point(c.X - 13.5, c.Y), 1.8, openY * 0.78);
            dc.DrawEllipse(pupil, null, new Point(c.X + 13.5, c.Y), 1.8, openY * 0.78);

            var glint = B(Color.FromArgb(235, 255, 255, 255));
            dc.DrawEllipse(glint, null, new Point(c.X - 14.4, c.Y - openY * 0.42), 1.25, 1.35);
            dc.DrawEllipse(glint, null, new Point(c.X + 11.6, c.Y - openY * 0.42), 1.25, 1.35);
        }

        // 鼻子
        var nose = new StreamGeometry();
        using (StreamGeometryContext ctx = nose.Open())
        {
            ctx.BeginFigure(new Point(c.X - 2.7, c.Y + 9), true, true);
            ctx.LineTo(new Point(c.X + 2.7, c.Y + 9), true, false);
            ctx.LineTo(new Point(c.X, c.Y + 11.8), true, false);
        }
        nose.Freeze();
        var noseBrush = B(NosePink);
        dc.DrawGeometry(noseBrush, null, nose);

        // 嘴 ω
        var mouthPen = new Pen(new SolidColorBrush(Palette.Pal(Color.FromArgb(190, 0xE8, 0xD8, 0xF0))), 1.2)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        mouthPen.Freeze();
        var m = new StreamGeometry();
        using (StreamGeometryContext ctx = m.Open())
        {
            ctx.BeginFigure(new Point(c.X, c.Y + 11.8), false, false);
            ctx.QuadraticBezierTo(new Point(c.X - 3.4, c.Y + 15.4), new Point(c.X - 6.6, c.Y + 11.6), true, false);
            ctx.BeginFigure(new Point(c.X, c.Y + 11.8), false, false);
            ctx.QuadraticBezierTo(new Point(c.X + 3.4, c.Y + 15.4), new Point(c.X + 6.6, c.Y + 11.6), true, false);
        }
        m.Freeze();
        dc.DrawGeometry(null, mouthPen, m);

        // 胡须
        var whisker = new Pen(new SolidColorBrush(Palette.Pal(Color.FromArgb(120, 0xE9, 0xE2, 0xFF))), 0.9)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        whisker.Freeze();
        for (int i = 0; i < 3; i++)
        {
            double dy = 4.5 + i * 4;
            dc.DrawLine(whisker, new Point(c.X - 19, c.Y + dy), new Point(c.X - 37, c.Y + dy - 4 + i * 2.2));
            dc.DrawLine(whisker, new Point(c.X + 19, c.Y + dy), new Point(c.X + 37, c.Y + dy - 4 + i * 2.2));
        }
    }

    private static void DrawEar(DrawingContext dc, Brush fur, Pen rim, Point a, Point b, Point c)
    {
        var geo = new StreamGeometry();
        using (StreamGeometryContext ctx = geo.Open())
        {
            ctx.BeginFigure(a, true, true);
            ctx.LineTo(b, true, false);
            ctx.LineTo(c, true, false);
        }
        geo.Freeze();
        dc.DrawGeometry(fur, rim, geo);

        double cx = (a.X + b.X + c.X) / 3;
        double cy = (a.Y + b.Y + c.Y) / 3;
        Point Shrink(Point p) => new(p.X + (cx - p.X) * 0.47, p.Y + (cy - p.Y) * 0.47);

        var ig = new StreamGeometry();
        using (StreamGeometryContext ctx = ig.Open())
        {
            ctx.BeginFigure(Shrink(a), true, true);
            ctx.LineTo(Shrink(b), true, false);
            ctx.LineTo(Shrink(c), true, false);
        }
        ig.Freeze();
        var inner = B(Palette.Pal(Color.FromArgb(155, EarInner.R, EarInner.G, EarInner.B)));
        dc.DrawGeometry(inner, null, ig);
    }

    // ---------- DJ 控制器 ----------

    private void DrawDeck(DrawingContext dc)
    {
        float pulse = BeatPulse;
        float level = BeatLevel;

        // 机身投影
        dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb(120, 0, 0, 0))), null, new Rect(12, 124, 276, 90), 12, 12);

        // 面板：俯视厚板（参考图那种一体机）
        var board = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        board.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x24, 0x23, 0x2B)), 0));
        board.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x15, 0x14, 0x19)), 0.35));
        board.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x0A, 0x09, 0x0D)), 0.85));
        board.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x0B, 0x0A, 0x0F)), 1));
        board.Freeze();
        var panel = new StreamGeometry();
        using (var pg = panel.Open())
        {
            pg.BeginFigure(new Point(24, 118), true, true);
            pg.LineTo(new Point(276, 118), false, false);
            pg.LineTo(new Point(290, 202), false, false);
            pg.LineTo(new Point(10, 202), true, false);
        }
        panel.Freeze();
        dc.DrawGeometry(board, null, panel);
        // 前脸厚度（靠自己这一侧）
        var lipFace = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        lipFace.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x18, 0x17, 0x1D)), 0));
        lipFace.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x04, 0x04, 0x06)), 1));
        lipFace.Freeze();
        var face = new StreamGeometry();
        using (var fg = face.Open())
        {
            fg.BeginFigure(new Point(10, 202), true, true);
            fg.LineTo(new Point(290, 202), false, false);
            fg.LineTo(new Point(286, 216), false, false);
            fg.LineTo(new Point(14, 216), true, false);
        }
        face.Freeze();
        dc.DrawGeometry(lipFace, null, face);

        dc.DrawLine(new Pen(B(Palette.Pal(Color.FromArgb(150, 0x00, 0x00, 0x00))), 0.9),
            new Point(11.0, 203.2), new Point(289.0, 203.2));
        dc.DrawLine(new Pen(B(Palette.Pal(Color.FromArgb(58, 0xB9, 0xA8, 0xFF))), 1.0),
            new Point(16.0, 214.6), new Point(284.0, 214.6));

        // 顶边高光（板材厚度）
        var topEdge = new Pen(B(Palette.Pal(Color.FromArgb(120, 0xD8, 0xD4, 0xE8))), 1.3);
        topEdge.Freeze();
        dc.DrawLine(topEdge, new Point(27, 118.9), new Point(273, 118.9));

        // 底板裙边
        dc.DrawRectangle(B(Palette.Pal(Color.FromRgb(0x05, 0x05, 0x08))), null, new Rect(14, 215, 272, 3));
        var footGlow = new Pen(B(Palette.Pal(Color.FromArgb((byte)(38 + pulse * 46), 0x8B, 0x6C, 0xFF))), 1.1);
        footGlow.Freeze();
        dc.DrawLine(footGlow, new Point(24, 216.6), new Point(276, 216.6));

        // 左右分区淡光，让两 deck 与中央 mixer 有层次
        dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb(16, 0xFF, 0xFF, 0xFF))), null, new Rect(16, 122, 82, 84), 7, 7);
        dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb(16, 0xFF, 0xFF, 0xFF))), null, new Rect(202, 122, 82, 84), 7, 7);

        // ---- 左 deck ----
        DrawMiniKeys(dc, 44, 123.5, 3);
        DrawPlatter(dc, new Point(64, 156), 25.5, 0);
        DrawDeckRow(dc, 64, 186, false);

        // ---- 右 deck ----
        DrawMiniKeys(dc, 232, 123.5, 3);
        DrawSmallKnob(dc, 21.5, 134);
        DrawSmallKnob(dc, 21.5, 147);
        DrawSmallKnob(dc, 278.5, 134);
        DrawSmallKnob(dc, 278.5, 147);
        DrawPlatter(dc, new Point(236, 156), 25.5, 47);
        DrawDeckRow(dc, 236, 186, true);

        // ---- 中央 mixer ----
        DrawEmbeddedScreen(dc, pulse);
        DrawLevelBar(dc, 113.5, level);
        DrawLevelBar(dc, 182.5, level);
        DrawCenterPanel(dc, level, pulse);
        DrawStamp(dc);
    }

    /// <summary>转盘上方那排小方键</summary>
    private void DrawSmallKnob(DrawingContext dc, double x, double y)
    {
        dc.DrawEllipse(B(Palette.Pal(Color.FromArgb(150, 0, 0, 0))), null, new Point(x, y + 1.2), 5.4, 5.4);
        dc.DrawEllipse(B(Palette.Pal(Color.FromRgb(0x2C, 0x2B, 0x35))), new Pen(B(Palette.Pal(Color.FromRgb(0x4E, 0x4D, 0x5C))), 0.8), new Point(x, y), 5.0, 5.0);
        dc.DrawEllipse(B(Palette.Pal(Color.FromArgb(160, 0xF0, 0xEE, 0xFF))), null, new Point(x, y - 1.8), 0.9, 2.2);
    }

    private void DrawMiniKeys(DrawingContext dc, double cx, double y, int count)
    {
        double step = 9;
        double x0 = cx - (count - 1) * step / 2 - 3;
        for (int i = 0; i < count; i++)
        {
            var r = new Rect(x0 + i * step, y - 2.4, 6, 4.8);
            dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromRgb(0x3A, 0x39, 0x44))), null, r, 1.4, 1.4);
            dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb(70, 0xFF, 0xFF, 0xFF))), null,
                new Rect(r.X, r.Y, r.Width, 1.4), 0.7, 0.7);
        }
    }

    /// <summary>转盘下方：一排圆键 + 一排彩色小 pad</summary>
    private void DrawDeckRow(DrawingContext dc, double cx, double y, bool right)
    {
        double step = 10.5;
        double x0 = cx - step * 1.5;
        for (int i = 0; i < 4; i++)
        {
            double x = x0 + i * step;
            bool play = right && i == 1;
            Color ring = play ? Palette.Pal(Color.FromRgb(0x5C, 0xFF, 0xB0)) : Palette.Pal(Color.FromRgb(0x5A, 0x58, 0x68));
            dc.DrawEllipse(B(Palette.Pal(Color.FromRgb(0x24, 0x23, 0x2C))), new Pen(B(ring), 1.0), new Point(x, y), 3.6, 3.6);
            if (play)
                dc.DrawEllipse(B(Palette.Pal(Color.FromArgb(200, 0x5C, 0xFF, 0xB0))), null, new Point(x, y), 1.7, 1.7);
            else
                dc.DrawEllipse(B(Palette.Pal(Color.FromArgb(90, 0xD8, 0xD4, 0xE8))), null, new Point(x, y), 1.0, 1.0);
        }

        // 下角 4 x 2 彩色小 pad
        Color[] cols =
        {
            Palette.Pal(Color.FromRgb(0x8B, 0x6C, 0xFF)), Palette.Pal(Color.FromRgb(0xB4, 0x8C, 0xFF)),
            Palette.Pal(Color.FromRgb(0xFF, 0x8F, 0xC8)), Palette.Pal(Color.FromRgb(0xFF, 0x63, 0xB0)),
            Palette.Pal(Color.FromRgb(0x5C, 0xFF, 0xB0)), Palette.Pal(Color.FromRgb(0x2B, 0xE6, 0xF0)),
            Palette.Pal(Color.FromRgb(0xFF, 0xC4, 0x4D)), Palette.Pal(Color.FromRgb(0xFF, 0x9A, 0x5C))
        };
        double pw = 9, ph = 4.6;
        double px0 = cx - (4 * pw + 3 * 2.0) / 2;
        for (int i = 0; i < 8; i++)
        {
            int col = i % 4, row = i / 4;
            double x = px0 + col * (pw + 2.0);
            double y2 = y + 5.0 + row * (ph + 1.2);
            Color c = cols[(i + (right ? 3 : 0)) % cols.Length];
            float lit = BeatPulse;
            dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb((byte)(18 + lit * 30), c.R, c.G, c.B))), null,
                new Rect(x - 0.7, y2 - 0.7, pw + 1.4, ph + 1.4), 1.8, 1.8);
            dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb((byte)(92 + lit * 54), c.R, c.G, c.B))), null,
                new Rect(x, y2, pw, ph), 1.4, 1.4);
        }
    }

    /// <summary>中央顶部嵌入式小屏</summary>
    private void DrawEmbeddedScreen(DrawingContext dc, float pulse)
    {
        // 屏幕先只留背板：不要字、不要内容，只要一块立起的黑玻璃
        var r = new Rect(134, 120.5, 32, 14.5);

        dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb(120, 0, 0, 0))), null,
            new Rect(r.X - 0.6, r.Y + 1.4, r.Width + 1.2, r.Height + 1.0), 2.2, 2.2);

        var glass = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        glass.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x10, 0x11, 0x18)), 0));
        glass.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x04, 0x04, 0x08)), 0.55));
        glass.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x02, 0x02, 0x05)), 1));
        glass.Freeze();
        dc.DrawRoundedRectangle(glass, new Pen(B(Palette.Pal(Color.FromArgb(190, 0x5E, 0x5C, 0x70))), 0.8), r, 1.8, 1.8);

        dc.DrawLine(new Pen(B(Palette.Pal(Color.FromArgb(46, 0xFF, 0xFF, 0xFF))), 0.7),
            new Point(r.X + 2.4, r.Y + 2.0), new Point(r.Right - 2.4, r.Y + 2.0));
    }

    /// <summary>竖直电平柱</summary>
    private void DrawLevelBar(DrawingContext dc, double x, float level)
    {
        for (int i = 0; i < 12; i++)
        {
            double y = 137 + i * 3.1;
            double lit = level * 12;
            Color c = i < 7 ? Mint : i < 10 ? Amber : Pink;
            byte a = (byte)(i < lit ? 240 : 26);
            dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb(a, c.R, c.G, c.B))), null, new Rect(x, y, 3.4, 2.0), 0.8, 0.8);
        }
    }

    private void DrawPlatter(DrawingContext dc, Point c, double r, double phase)
    {
        float pulse = BeatPulse;
        double spinRad = _spin * Math.PI / 180.0;

        double ringR = r - 4.4;

        // 凹槽
        dc.DrawEllipse(B(Palette.Pal(Color.FromRgb(0x04, 0x04, 0x07))), null, c, r + 2.0, r + 2.0);

        // 外圈金属
        dc.DrawEllipse(B(Palette.Pal(Color.FromRgb(0x2C, 0x2B, 0x35))),
            new Pen(B(Palette.Pal(Color.FromRgb(0x50, 0x4F, 0x5E))), 1.5), c, r, r);

        // 内盘
        var face = new RadialGradientBrush
        {
            GradientOrigin = new Point(0.34, 0.28),
            Center = new Point(0.5, 0.5),
            RadiusX = 0.72,
            RadiusY = 0.72
        };
        face.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x22, 0x21, 0x2A)), 0));
        face.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x0A, 0x0A, 0x0F)), 1));
        face.Freeze();
        dc.DrawEllipse(face, null, c, r - 1.6, r - 1.6);

        // 放射密纹：跟着转速走，暂停就静止
        var spoke = new Pen(new SolidColorBrush(Palette.Pal(Color.FromArgb(34, 0xFF, 0xFF, 0xFF))), 0.5);
        spoke.Freeze();
        for (int i = 0; i < 64; i++)
        {
            double a = spinRad + i * Math.PI / 32;
            dc.DrawLine(spoke,
                new Point(c.X + Math.Cos(a) * 6.0, c.Y + Math.Sin(a) * 6.0),
                new Point(c.X + Math.Cos(a) * (ringR - 1.2), c.Y + Math.Sin(a) * (ringR - 1.2)));
        }

        // 白色发光环：参考图最醒目的那圈，画在内盘之上
        var halo = new Pen(B(Palette.Pal(Color.FromArgb((byte)(44 + pulse * 80), 0xFF, 0xFF, 0xFF))), 7.5);
        halo.Freeze();
        dc.DrawEllipse(null, halo, c, ringR, ringR);

        var ring = new Pen(B(Palette.Pal(Color.FromArgb(242, 0xF8, 0xF6, 0xFF))), 2.7);
        ring.Freeze();
        dc.DrawEllipse(null, ring, c, ringR, ringR);

        var inner = new Pen(B(Palette.Pal(Color.FromArgb(110, 0xF0, 0xEE, 0xFF))), 0.9);
        inner.Freeze();
        dc.DrawEllipse(null, inner, c, ringR - 3.4, ringR - 3.4);
        dc.DrawEllipse(null, inner, c, ringR - 6.2, ringR - 6.2);

        // 定位亮弧：暂停时停住
        var mark = new StreamGeometry();
        using (var g = mark.Open())
        {
            Point p0 = new(c.X + Math.Cos(spinRad) * ringR, c.Y + Math.Sin(spinRad) * ringR);
            Point p1 = new(c.X + Math.Cos(spinRad + 1.25) * ringR, c.Y + Math.Sin(spinRad + 1.25) * ringR);
            g.BeginFigure(p0, false, false);
            g.ArcTo(p1, new Size(ringR, ringR), 0, false, SweepDirection.Clockwise, true, false);
        }
        mark.Freeze();
        var markPen = new Pen(B(Palette.Pal(Color.FromArgb(255, 0xFF, 0xFF, 0xFF))), 3.2);
        markPen.Freeze();
        dc.DrawGeometry(null, markPen, mark);

        // 中心盘 + 银轴
        dc.DrawEllipse(B(Palette.Pal(Color.FromRgb(0x0A, 0x0A, 0x0F))),
            new Pen(B(Palette.Pal(Color.FromArgb(110, 0xE8, 0xE4, 0xF8))), 1.0), c, 8.2, 8.2);
        dc.DrawEllipse(B(Palette.Pal(Color.FromRgb(0xD8, 0xD4, 0xE6))), null, c, 2.6, 2.6);
        dc.DrawEllipse(B(Palette.Pal(Color.FromArgb(140, 0xFF, 0xFF, 0xFF))), null, c, 1.1, 1.1);
    }

    /// <summary>中央：4x4 打击垫 + 双推子 + 交叉推子</summary>
    private void DrawCenterPanel(DrawingContext dc, float level, float pulse)
    {
        Color[] keyCols =
        {
            Palette.Pal(Color.FromRgb(0x8B, 0x6C, 0xFF)),
            Palette.Pal(Color.FromRgb(0xFF, 0x63, 0xB0)),
            Palette.Pal(Color.FromRgb(0xFF, 0x9A, 0x5C)),
            Palette.Pal(Color.FromRgb(0x5C, 0xFF, 0xB0)),
            Palette.Pal(Color.FromRgb(0x2B, 0xE6, 0xF0)),
            Palette.Pal(Color.FromRgb(0x6C, 0x9B, 0xFF)),
            Palette.Pal(Color.FromRgb(0xFF, 0xD2, 0x4D)),
            Palette.Pal(Color.FromRgb(0xFF, 0x5C, 0x7A))
        };

        for (int i = 0; i < 8; i++)
        {
            Point pc = PadCenter(i);
            Color c = keyCols[i];

            // 平时就亮着，猫爪按下去只是再闪一下
            bool hit = _tapPad == i && _arm > 0.3;

            const double half = 5.8;
            var r = new Rect(pc.X - half, pc.Y - half, half * 2, half * 2);

            if (hit)
            {
                dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb(150, c.R, c.G, c.B))), null,
                    new Rect(r.X - 3.2, r.Y - 3.2, r.Width + 6.4, r.Height + 6.4), 6, 6);
                dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb(80, 0xFF, 0xFF, 0xFF))), null,
                    new Rect(r.X - 1.5, r.Y - 1.5, r.Width + 3.0, r.Height + 3.0), 5, 5);
            }

            dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb((byte)(hit ? 250 : 150), c.R, c.G, c.B))),
                new Pen(B(Palette.Pal(Color.FromArgb((byte)(hit ? 255 : 190), 0xFF, 0xFF, 0xFF))), 0.5), r, 2.2, 2.2);

            dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromArgb((byte)(hit ? 210 : 90), 0xFF, 0xFF, 0xFF))), null,
                new Rect(r.X + 1.1, r.Y + 1.0, r.Width - 2.2, 1.8), 0.9, 0.9);
        }

        // 两条竖推子
        DrawVFader(dc, 118.5, 140, 188, 0.72f);
        DrawVFader(dc, 181.5, 140, 188, 0.34f);

        // 交叉推子
        double trackTop = 194;
        dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromRgb(0x08, 0x08, 0x0C))), null, new Rect(122, trackTop, 56, 3.4), 1.7, 1.7);
        double cx = 124 + Math.Clamp(level, 0, 1) * 50;
        dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromRgb(0xE8, 0xE4, 0xF4))),
            new Pen(B(Palette.Pal(Color.FromArgb(150, 0x8B, 0x6C, 0xFF))), 0.6), new Rect(cx, trackTop - 2.4, 5.4, 8.2), 1.4, 1.4);
    }



    /// <summary>台面左下角极小的一行防伪字母：TXJ</summary>
    private static void DrawStamp(DrawingContext dc)
    {
        var tf = new Typeface(new FontFamily("Segoe UI, Arial"), FontStyles.Normal,
            FontWeights.Bold, FontStretches.Normal);
        var ft = new FormattedText("TXJ", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            tf, 4.6, B(Palette.Pal(Color.FromArgb(150, 0xDE, 0xD8, 0xF6))), 1.0);
        dc.DrawText(ft, new Point(30.0, 201.6));
    }
    private static void DrawVFader(DrawingContext dc, double x, double y0, double y1, double pos)
    {
        dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromRgb(0x07, 0x07, 0x0B))), null, new Rect(x - 1.4, y0, 2.8, y1 - y0), 1, 1);
        double cy = y1 - (y1 - y0) * pos;
        dc.DrawRoundedRectangle(B(Palette.Pal(Color.FromRgb(0xE6, 0xE2, 0xF2))),
            new Pen(B(Palette.Pal(Color.FromArgb(120, 0x8B, 0x6C, 0xFF))), 0.5), new Rect(x - 3.6, cy - 3.2, 7.2, 6.4), 1.4, 1.4);
        dc.DrawRectangle(B(Palette.Pal(Color.FromArgb(150, 0xFF, 0xFF, 0xFF))), null, new Rect(x - 3.0, cy - 1.6, 6.0, 0.9));
    }

    /// <summary>16 个打击垫的中心点</summary>
    public static Point PadCenter(int i)
    {
        int col = i % 2, row = i / 2;
        return new Point(143.5 + col * 15.5, 147 + row * 13.0);
    }

    private void DrawKnob(DrawingContext dc, Point c, double r)
    {
        var baseRing = B(Palette.Pal(Color.FromRgb(0x2E, 0x2C, 0x38)));
        dc.DrawEllipse(baseRing, null, c, r, r);

        var cap = new RadialGradientBrush
        {
            GradientOrigin = new Point(0.35, 0.3),
            Center = new Point(0.5, 0.5),
            RadiusX = 0.6,
            RadiusY = 0.6
        };
        cap.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x6E, 0x6B, 0x7E)), 0));
        cap.GradientStops.Add(new GradientStop(Palette.Pal(Color.FromRgb(0x24, 0x22, 0x2E)), 1));
        cap.Freeze();
        dc.DrawEllipse(cap, null, c, r * 0.78, r * 0.78);

        var notch = new Pen(new SolidColorBrush(Palette.Pal(Color.FromArgb(210, 0xD8, 0xD2, 0xF0))), 1.0)
        {
            StartLineCap = PenLineCap.Round
        };
        notch.Freeze();
        double a = -Math.PI / 2 + Math.Sin(_time * 0.7 + c.X) * 0.6;
        dc.DrawLine(notch,
            new Point(c.X + Math.Cos(a) * r * 0.2, c.Y + Math.Sin(a) * r * 0.2),
            new Point(c.X + Math.Cos(a) * r * 0.66, c.Y + Math.Sin(a) * r * 0.66));
    }

    // ---------- 爪子 ----------

    private void DrawPaws(DrawingContext dc)
    {
        float pulse = BeatPulse;

        var paw = B(Light ? Palette.Pal(Color.FromRgb(0x2A, 0x2A, 0x34)) : Palette.Pal(Color.FromRgb(0x0A, 0x0A, 0x0E)));
        var pawEdge = new Pen(new SolidColorBrush(Palette.Pal(Color.FromArgb(26, 0xD8, 0xD2, 0xF0))), 0.9);
        pawEdge.Freeze();

        // 左爪：搭在左唱盘上
        double leftX = 64;
        double leftY = 154 - pulse * 2.2;

        dc.DrawEllipse(paw, pawEdge, new Point(leftX, leftY), 15.0, 10.0);
        DrawToes(dc, leftX, leftY);

        // 右爪：要么搭在右盘，要么伸到某颗打击垫上按一下
        double ease = _arm * _arm * (3 - 2 * _arm);
        double restX = 236, restY = 154 - pulse * 2;
        double targetX = restX, targetY = restY;

        if (_tapBtn == 0) { targetX = 228; targetY = 186; }
        else if (_tapBtn == 1) { targetX = 240; targetY = 186; }
        else if (_tapPad >= 0)
        {
            Point pc = PadCenter(_tapPad);
            targetX = pc.X;
            targetY = pc.Y - 1.5;
        }

        double rightX = restX + (targetX - restX) * ease;
        double rightY = restY + (targetY - restY) * ease;

        var legPen = new Pen(paw, 6.2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        legPen.Freeze();
        dc.DrawLine(legPen, new Point(124, 100), new Point(leftX, leftY));
        dc.DrawLine(legPen, new Point(176, 100), new Point(rightX, rightY));

        dc.DrawEllipse(paw, pawEdge, new Point(rightX, rightY), 14.6, 9.8);
        DrawToes(dc, rightX, rightY);
    }

    private void DrawToes(DrawingContext dc, double x, double y)
    {
        var glint = B(Palette.Pal(Color.FromArgb(60, 0xEC, 0xE2, 0xFF)));
        dc.DrawEllipse(glint, null, new Point(x - 3.4, y - 2.8), 5.2, 2.4);

        var slit = new Pen(new SolidColorBrush(Palette.Pal(Color.FromArgb(150, 0x14, 0x10, 0x1E))), 0.8);
        slit.Freeze();
        for (int i = -1; i <= 1; i++)
            dc.DrawLine(slit, new Point(x + i * 4.0, y + 3.6), new Point(x + i * 4.5, y + 7.2));
    }
}