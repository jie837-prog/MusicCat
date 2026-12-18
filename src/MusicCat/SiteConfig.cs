using System;
using System.IO;
using System.Text.Json;

namespace MusicCat;

/// <summary>
/// 站点地址：官网、下载页与更新清单都从这里取。
/// 开源仓库里只保留占位域名，自己发布时有两种改法：
///   1) 改下面的 <see cref="Placeholder"/>；
///   2) 不动代码，在 %APPDATA%\FrameLab\MusicCat\site.json 里写 { "base": "https://你的站点根" }。
/// </summary>
public static class SiteConfig
{
    /// <summary>占位域名，换成自己的静态站根地址即可。</summary>
    public const string Placeholder = "https://musiccat.example.com";

    public static string Base { get; private set; } = Placeholder;

    /// <summary>更新清单候选地址，按顺序尝试。</summary>
    public static string[] FeedUrls
    {
        get
        {
            string b = Base.TrimEnd('/');
            return new[] { b + "/assets/musiccat.json" };
        }
    }

    public static void Init(string baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl)) return;
        Base = baseUrl.Trim().TrimEnd('/');
    }

    /// <summary>site.json 覆盖，换站点不用重新编译。</summary>
    public static void LoadLocal()
    {
        try
        {
            string p = Path.Combine(CatSettingsStore.Directory, "site.json");
            if (!File.Exists(p)) return;

            using var doc = JsonDocument.Parse(File.ReadAllText(p));
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return;
            if (!doc.RootElement.TryGetProperty("base", out var b)) return;
            if (b.ValueKind != JsonValueKind.String) return;

            Init(b.GetString());
        }
        catch
        {
        }
    }
}
