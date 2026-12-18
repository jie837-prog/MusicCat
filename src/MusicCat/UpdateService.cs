using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace MusicCat;

public sealed record UpdateInfo(string Version, string Url, string Notes)
{
    public bool IsNewer => string.CompareOrdinal(Version, UpdateService.Current) > 0;
}

public sealed record ChangelogEntry(string Version, string Date, string[] Notes);

/// <summary>
/// 版本号、更新日志与检查更新。
/// 更新源是站点上的 musiccat.json：{ "version": "1.7.0", "windows_url": "...", "notes": [...] }
/// 候选地址按顺序尝试，全部失败才返回 null，失败原因写进日志。
/// </summary>
public static class UpdateService
{
    public const string Current = "1.8.0";

    /// <summary>官网 / 下载页根地址，来自 SiteConfig（开源版只有占位域名）。</summary>
    public static string SiteUrl => SiteConfig.Base;

    /// <summary>更新清单候选地址，按顺序尝试。</summary>
    public static string[] FeedUrls => SiteConfig.FeedUrls;

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            AllowAutoRedirect = true
        };
        var c = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(12) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("MusicCat/1.8");
        c.DefaultRequestHeaders.Accept.ParseAdd("application/json, */*");
        c.DefaultRequestHeaders.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true };
        return c;
    }

    public static readonly ChangelogEntry[] Changelog =
    {
        new("1.8.0", "2026-12-19", new[]
        {
            "设置新增「主题」：跟随系统 / 深色 / 白色，切换后挂件与设置页一起变",
            "白色主题：猫、打碟机、底部播放器、设置页整体变白，绿色眼睛、黑瞳孔和彩色打击垫保持原样",
            "设置新增「语言」：中文 / English，整个设置页与更新日志即时切换",
            "修复白色主题下淡色文字发白看不清的问题，正文与按钮统一压深"
        }),
        new("1.7.2", "2026-12-18", new[]
        {
            "开源整理：站点与更新源地址全部抽到 SiteConfig，源码里不再写死任何第三方域名",
            "换站点不必改代码，在 %APPDATA%\\FrameLab\\MusicCat\\site.json 写 { \"base\": \"https://你的站点根\" } 即可",
            "清理反编译残留的乱码注释，刷新全部中文文案"
        }),
        new("1.7.1", "2026-12-18", new[]
        {
            "修复致命崩溃：1.7.0 一启动就闪退、双击后什么都没有、只剩进度条",
            "根因是节拍亮度属性写成自我调用，首次绘制即栈溢出，现已改正",
            "重启、退出再打开都能稳定恢复挂件，不再变透明幽灵应用"
        }),
        new("1.7.0", "2026-12-18", new[]
        {
            "粒子效果跟随播放状态：放歌时粒子略多、安静时几乎看不见",
            "新增全局快捷键，默认 Alt + Shift + M 一键置顶 / 取消置顶，可在设置里自己改",
            "新增省电模式：去掉粒子、不眨眼、转盘不转、身体不跳、爪子不按，只保留进度与歌词",
            "新增多屏镜像：最多 5 个镜像窗口，可分别铺在不同显示器，与主挂件同步",
            "设置窗最大化改成真正的整屏铺满，会盖住任务栏",
            "官网下载区新增“1 列”布局，一行只排一个应用"
        }),
        new("1.6.0", "2026-12-18", new[]
        {
            "修复重大 bug：双击挂件会把猫 / 打碟机切换掉，最后只剩一根进度条",
            "挂件永久合并成一个整体，双击不再改变形态，任何情况都不会再“消失”",
            "修复坏配置：启动时自动把挂件拉回完整形态，不用再任务管理器杀进程",
            "“重置位置”升级为整只复位：形态、缩放、透明度、锁定一次恢复",
            "右键菜单新增“恢复完整挂件（卡住时点这个）”"
        }),
        new("1.5.0", "2026-12-18", new[]
        {
            "打击垫改成 2 列 × 4 行共 8 颗，平时常亮，猫爪按下时闪一下",
            "台面左下角加 TXJ 防伪小字",
            "更新日志独立成弹窗，从版本更新旁边打开",
            "设置窗口新增最小化 / 最大化",
            "检查更新加进度条，修连不上更新服务器"
        }),
        new("1.4.0", "2026-12-18", new[]
        {
            "修复挂件拖不动：透明区不再拦截鼠标",
            "压缩歌词与播放条间距，占位更小",
            "设置新增检查更新与历史更新日志",
            "修正官网链接，直接跳转极帧社官网"
        }),
        new("1.3.0", "2026-12-18", new[]
        {
            "修复挂件右侧被裁：窗口宽度改按真实像素计算",
            "修复在线歌词抓不到：改为解析完整搜索结果并按歌手匹配",
            "播放条改为 上一首 / 播放 / 下一首 / 歌词 / 设置",
            "设置改成独立窗口：左侧分类导航 + 右侧卡片",
            "新增系统音量调节、实时日志"
        }),
        new("1.2.0", "2026-12-18", new[]
        {
            "设置独立成弹窗，挂件内不再有设置面板",
            "新增托盘菜单、单实例、开机自启",
            "新增图标与安装包"
        }),
        new("1.1.0", "2026-12-18", new[]
        {
            "打碟机重绘：正圆转盘 + 白色发光环 + 放射纹",
            "中央打击垫改为常亮，只在猫爪按下时点亮",
            "歌词三行滚动、进度条可拖动跳转"
        }),
        new("1.0.0", "2026-12-17", new[]
        {
            "首个版本：透明桌面挂件、纯黑剪影猫打碟",
            "读取系统媒体会话（歌名 / 歌手 / 播放状态）",
            "播放时转盘旋转、猫爪随机按键"
        })
    };

    public static async Task<UpdateInfo?> CheckAsync()
    {
        foreach (string url in FeedUrls)
        {
            try
            {
                string json = await Http.GetStringAsync(url);
                UpdateInfo? info = Parse(json);
                if (info != null) return info;
                CrashLogger.Write(null, "checkupdate: 解析失败 " + url);
            }
            catch (Exception ex)
            {
                CrashLogger.Write(ex, "checkupdate " + url);
            }
        }
        return null;
    }

    private static UpdateInfo? Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return null;

        string version = root.TryGetProperty("version", out var v) ? (v.GetString() ?? "") : "";
        if (string.IsNullOrWhiteSpace(version)) return null;

        string url = SiteUrl;
        if (root.TryGetProperty("windows_url", out var w) && w.ValueKind == JsonValueKind.String)
            url = w.GetString() ?? url;

        string notes = "";
        if (root.TryGetProperty("notes", out var n))
        {
            if (n.ValueKind == JsonValueKind.Array)
            {
                var sb = new System.Text.StringBuilder();
                foreach (var item in n.EnumerateArray())
                    sb.Append("\u00b7 ").Append(item.GetString()).Append('\n');
                notes = sb.ToString().TrimEnd();
            }
            else if (n.ValueKind == JsonValueKind.String)
            {
                notes = n.GetString() ?? "";
            }
        }

        return new UpdateInfo(version.Trim(), url, notes);
    }

    /// <summary>--check-update 用：把每个候选地址的真实结果写成文本，方便定位网络问题。</summary>
    public static async Task<string> DiagnoseAsync()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append("current=").Append(Current).Append('\n');
        sb.Append("runtime=").Append(Environment.Version).Append('\n');
        foreach (string url in FeedUrls)
        {
            sb.Append("--- ").Append(url).Append('\n');
            try
            {
                using var resp = await Http.GetAsync(url);
                sb.Append("status=").Append((int)resp.StatusCode)
                  .Append(" type=").Append(resp.Content.Headers.ContentType?.MediaType ?? "-").Append('\n');
                string body = await resp.Content.ReadAsStringAsync();
                sb.Append("len=").Append(body.Length).Append('\n');
                sb.Append("head=").Append(body.Length > 160 ? body.Substring(0, 160) : body).Append('\n');
                UpdateInfo? info = Parse(body);
                sb.Append("parsed=").Append(info == null ? "null" : info.Version).Append('\n');
            }
            catch (Exception ex)
            {
                sb.Append("error=").Append(ex.GetType().FullName).Append(" :: ").Append(ex.Message).Append('\n');
                if (ex.InnerException != null)
                    sb.Append("inner=").Append(ex.InnerException.Message).Append('\n');
            }
        }
        return sb.ToString();
    }
}
