using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;

namespace MusicCat;

public sealed record LyricLine(TimeSpan Time, string Text);

/// <summary>一份排好序的歌词。空文档表示没找到，界面自己显示提示。</summary>
public sealed class LyricsDocument
{
    public static readonly LyricsDocument Empty = new(Array.Empty<LyricLine>(), "");

    public IReadOnlyList<LyricLine> Lines { get; }
    public string Source { get; }

    public LyricsDocument(IReadOnlyList<LyricLine> lines, string source)
    {
        Lines = lines;
        Source = source;
    }

    public bool HasLyrics => Lines.Count > 0;

    /// <summary>返回当前行下标；还没到第一句时返回 -1。</summary>
    public int IndexAt(TimeSpan position)
    {
        if (Lines.Count == 0) return -1;

        int lo = 0, hi = Lines.Count - 1, found = -1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (Lines[mid].Time <= position)
            {
                found = mid;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return found;
    }
}

/// <summary>
/// 歌词：先找本地 %APPDATA%\FrameLab\FrameHUD\lyrics 下的 .lrc，
/// 找不到再（可选）从网易云公开接口取一份并缓存成 lrc。全程失败静默。
/// </summary>
public static class LyricsService
{
    private static readonly HttpClient Http = CreateClient();
    private static readonly Dictionary<string, LyricsDocument> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object Gate = new();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            "User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/122.0 Safari/537.36");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Referer", "https://music.163.com/");
        return client;
    }

    public static string Key(string title, string artist) => $"{artist} - {title}".Trim(' ', '-');

    public static async Task<LyricsDocument> LoadAsync(string title, string artist, bool allowOnline)
    {
        if (string.IsNullOrWhiteSpace(title)) return LyricsDocument.Empty;

        string key = Key(title, artist);
        lock (Gate)
        {
            if (Cache.TryGetValue(key, out LyricsDocument? hit)) return hit;
        }

        LyricsDocument doc = LyricsDocument.Empty;

        string? local = FindLocal(title, artist);
        if (local != null)
        {
            doc = Parse(File.ReadAllText(local, Encoding.UTF8), "本地歌词");
        }

        if (doc.Lines.Count < 3 && allowOnline)
        {
            LyricsDocument online = await FetchOnlineAsync(title, artist);
            if (online.Lines.Count > doc.Lines.Count) doc = online;
        }

        lock (Gate)
        {
            if (Cache.Count > 24) Cache.Clear();
            Cache[key] = doc;
        }
        return doc;
    }

    private static string? FindLocal(string title, string artist)
    {
        try
        {
            string dir = CatSettingsStore.LyricsDir;
            if (!Directory.Exists(dir)) return null;

            string[] files = Directory.GetFiles(dir, "*.lrc", SearchOption.TopDirectoryOnly);
            if (files.Length == 0) return null;

            string[] wanted =
            {
                Sanitize($"{artist} - {title}"),
                Sanitize(title),
                Sanitize($"{title} - {artist}")
            };

            foreach (string file in files)
            {
                string name = Sanitize(Path.GetFileNameWithoutExtension(file));
                foreach (string want in wanted)
                {
                    if (want.Length > 0 && name.Equals(want, StringComparison.OrdinalIgnoreCase))
                        return file;
                }
            }

            // 再做一次包含匹配，容忍 "(Live)" "feat." 这类尾巴。
            foreach (string file in files)
            {
                string name = Sanitize(Path.GetFileNameWithoutExtension(file));
                if (name.Length > 2 && Sanitize(title).Length > 2 &&
                    (name.Contains(Sanitize(title), StringComparison.OrdinalIgnoreCase) ||
                     Sanitize(title).Contains(name, StringComparison.OrdinalIgnoreCase)))
                {
                    return file;
                }
            }
        }
        catch
        {
        }
        return null;
    }

    private static string Sanitize(string raw)
    {
        var sb = new StringBuilder(raw.Length);
        foreach (char c in raw)
        {
            if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.')
                sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString().Trim();
    }

    private static async Task<LyricsDocument> FetchOnlineAsync(string title, string artist)
    {
        try
        {
            string keyword = Uri.EscapeDataString((title + " " + artist).Trim());
            string searchUrl =
                "https://music.163.com/api/search/get/web?s=" + keyword + "&type=1&offset=0&total=true&limit=8";

            string searchJson = await Http.GetStringAsync(searchUrl);
            using var sdoc = System.Text.Json.JsonDocument.Parse(searchJson);
            if (!sdoc.RootElement.TryGetProperty("result", out var result)) return LyricsDocument.Empty;
            if (!result.TryGetProperty("songs", out var songs)) return LyricsDocument.Empty;
            if (songs.ValueKind != System.Text.Json.JsonValueKind.Array || songs.GetArrayLength() == 0)
                return LyricsDocument.Empty;

            // pick the first song whose artist matches (fallback: first song)
            long id = 0;
            for (int s = 0; s < songs.GetArrayLength(); s++)
            {
                var song = songs[s];
                if (!song.TryGetProperty("id", out var idEl)) continue;
                long candidate = idEl.GetInt64();
                if (id == 0) id = candidate;
                if (string.IsNullOrWhiteSpace(artist)) break;
                if (song.TryGetProperty("artists", out var artists) && artists.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    bool hit = false;
                    for (int a = 0; a < artists.GetArrayLength(); a++)
                    {
                        if (artists[a].TryGetProperty("name", out var n) &&
                            n.GetString()!.Contains(artist, StringComparison.OrdinalIgnoreCase))
                        { hit = true; break; }
                    }
                    if (hit) { id = candidate; break; }
                }
            }
            if (id == 0) return LyricsDocument.Empty;

            string lyricJson = await Http.GetStringAsync(
                "https://music.163.com/api/song/lyric?id=" + id + "&lv=-1&kv=-1&tv=-1");

            using var ldoc = System.Text.Json.JsonDocument.Parse(lyricJson);
            if (!ldoc.RootElement.TryGetProperty("lrc", out var lrcEl)) return LyricsDocument.Empty;
            if (!lrcEl.TryGetProperty("lyric", out var lyricEl)) return LyricsDocument.Empty;
            string lrc = lyricEl.GetString() ?? string.Empty;

            LyricsDocument doc = Parse(lrc, "\u5728\u7EBF\u6B4C\u8BCD");
            if (!doc.HasLyrics) return doc;

            TryCache(title, artist, lrc);
            return doc;
        }
        catch
        {
            return LyricsDocument.Empty;
        }
    }

    private static void TryCache(string title, string artist, string lrc)
    {
        try
        {
            string file = Path.Combine(CatSettingsStore.LyricsDir, SafeName($"{artist} - {title}") + ".lrc");
            if (!File.Exists(file)) File.WriteAllText(file, lrc, new UTF8Encoding(false));
        }
        catch
        {
        }
    }

    private static string SafeName(string raw)
    {
        var sb = new StringBuilder(raw.Length);
        foreach (char c in raw)
        {
            sb.Append(Path.GetInvalidFileNameChars().Contains(c) ? '_' : c);
        }
        string name = sb.ToString().Trim();
        if (name.Length == 0) name = "lyrics";
        if (name.Length > 96) name = name[..96];
        return name;
    }

    private static readonly Regex TimeTag = new(@"\[(\d{1,3}):(\d{1,2})(?:[.:](\d{1,3}))?\]", RegexOptions.Compiled);
    private static readonly Regex OffsetTag = new(@"\[offset:\s*([+-]?\d+)\s*\]", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static LyricsDocument Parse(string raw, string source)
    {
        if (string.IsNullOrWhiteSpace(raw)) return LyricsDocument.Empty;

        raw = raw.Replace("\r\n", "\n").Replace('\r', '\n');

        int offsetMs = 0;
        Match offset = OffsetTag.Match(raw);
        if (offset.Success && int.TryParse(offset.Groups[1].Value, NumberStyles.Integer,
                CultureInfo.InvariantCulture, out int ms))
        {
            offsetMs = ms;
        }

        var lines = new List<LyricLine>();
        foreach (string line in raw.Split('\n'))
        {
            MatchCollection tags = TimeTag.Matches(line);
            if (tags.Count == 0) continue;

            string text = TimeTag.Replace(line, "").Trim();
            if (text.Length == 0) continue;

            foreach (Match tag in tags)
            {
                int minute = int.Parse(tag.Groups[1].Value, CultureInfo.InvariantCulture);
                int second = int.Parse(tag.Groups[2].Value, CultureInfo.InvariantCulture);
                int frac = 0;
                if (tag.Groups[3].Success)
                {
                    string f = tag.Groups[3].Value;
                    frac = f.Length switch
                    {
                        1 => int.Parse(f, CultureInfo.InvariantCulture) * 100,
                        2 => int.Parse(f, CultureInfo.InvariantCulture) * 10,
                        _ => int.Parse(f[..3], CultureInfo.InvariantCulture)
                    };
                }

                var time = new TimeSpan(0, 0, minute, second, frac) + TimeSpan.FromMilliseconds(offsetMs);
                if (time < TimeSpan.Zero) time = TimeSpan.Zero;
                lines.Add(new LyricLine(time, text));
            }
        }

        if (lines.Count == 0) return LyricsDocument.Empty;

        lines.Sort((a, b) => a.Time.CompareTo(b.Time));
        return new LyricsDocument(lines, source);
    }
}