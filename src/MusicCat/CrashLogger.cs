using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;

namespace MusicCat;

/// <summary>闪退日志：每次异常单独落一个文件，保留最近 30 份，不弹任何对话框。</summary>
public static class CrashLogger
{
    private static readonly object Gate = new();

    public static string Directory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FrameLab", "MusicCat", "logs");

    public static string LastFile { get; private set; } = "";

    private static string Version =>
        Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    public static void Write(Exception? ex, string source)
    {
        try
        {
            lock (Gate)
            {
                System.IO.Directory.CreateDirectory(Directory);

                string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
                string path = Path.Combine(Directory, $"crash-{stamp}.log");
                var sb = new StringBuilder();
                sb.AppendLine("MusicCat 异常记录");
                sb.AppendLine($"时间    : {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
                sb.AppendLine($"版本    : {Version}");
                sb.AppendLine($"系统    : {Environment.OSVersion} ({Environment.Version})");
                sb.AppendLine($"来源    : {source}");
                sb.AppendLine($"进程    : {Environment.ProcessPath}");
                sb.AppendLine(new string('-', 60));
                sb.AppendLine(ex?.ToString() ?? "(无异常对象)");
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                LastFile = path;
                Trim();
            }
        }
        catch
        {
        }
    }

    private static void Trim()
    {
        try
        {
            var files = new DirectoryInfo(Directory).GetFiles("crash-*.log");
            if (files.Length <= 30) return;
            Array.Sort(files, (a, b) => a.CreationTimeUtc.CompareTo(b.CreationTimeUtc));
            for (int i = 0; i < files.Length - 30; i++)
            {
                try { files[i].Delete(); } catch { }
            }
        }
        catch
        {
        }
    }

    public static void OpenFolder()
    {
        try
        {
            System.IO.Directory.CreateDirectory(Directory);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{Directory}\"") { UseShellExecute = true });
        }
        catch
        {
        }
    }
}