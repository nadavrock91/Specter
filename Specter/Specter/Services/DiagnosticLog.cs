using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Maui.Storage;

namespace Specter.Services;

public static class DiagnosticLog
{
    private const int MaxBytes = 1024 * 1024;
    private const int FirstChanceLimit = 50;
    private static readonly object Gate = new();
    private static readonly Queue<string> RecentFirstChance = new();
    [ThreadStatic] private static bool _writing;
    private static bool _subscribed;

    public static string PathOnThisDevice => Path.Combine(FileSystem.AppDataDirectory,
        "specter-diagnostics.log");

    public static void Start()
    {
        try
        {
            lock (Gate)
            {
                if (_subscribed) return;
                _subscribed = true;
            }
            AppDomain.CurrentDomain.FirstChanceException += (_, e) => CaptureFirstChance(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                Fatal("AppDomain.UnhandledException", e.ExceptionObject as Exception,
                    $"IsTerminating={e.IsTerminating}");
            TaskScheduler.UnobservedTaskException += (_, e) =>
                Fatal("TaskScheduler.UnobservedTaskException", e.Exception);
            Write("Diagnostics started");
        }
        catch { /* Logging must not change app behavior. */ }
    }

    public static void Write(string message)
    {
        try
        {
            if (_writing) return;
            _writing = true;
            lock (Gate) AppendLocked($"{DateTimeOffset.UtcNow:O} {message}{Environment.NewLine}");
        }
        catch { /* Logging must not change app behavior. */ }
        finally { _writing = false; }
    }

    public static void Fatal(string source, Exception? exception, string? detail = null)
    {
        try
        {
            if (_writing) return;
            _writing = true;
            lock (Gate)
            {
                var text = new StringBuilder();
                text.AppendLine($"{DateTimeOffset.UtcNow:O} FATAL {source} {Redact(detail ?? "")}");
                text.AppendLine(FormatException(exception));
                text.AppendLine("Recent first-chance exceptions (newest last):");
                foreach (string item in RecentFirstChance) text.AppendLine(item);
                AppendLocked(text.ToString());
            }
        }
        catch { /* Logging must not change app behavior. */ }
        finally { _writing = false; }
    }

    public static string ReadAll()
    {
        try
        {
            lock (Gate) return File.Exists(PathOnThisDevice)
                ? File.ReadAllText(PathOnThisDevice) : "";
        }
        catch { return ""; }
    }

    public static bool Clear()
    {
        try
        {
            lock (Gate)
            {
                RecentFirstChance.Clear();
                File.WriteAllText(PathOnThisDevice, "");
            }
            return true;
        }
        catch { return false; }
    }

    public static string PageName(Page? page) => page?.GetType().FullName ?? "<none>";

    public static string StackState(INavigation? navigation)
    {
        try
        {
            if (navigation == null) return "navigation=<none>";
            return $"shell={PageName(Shell.Current?.CurrentPage)} " +
                $"depth={navigation.NavigationStack.Count} modalDepth={navigation.ModalStack.Count} " +
                $"navigation=[{string.Join(",", navigation.NavigationStack.Select(PageName))}] " +
                $"modal=[{string.Join(",", navigation.ModalStack.Select(PageName))}]";
        }
        catch { return "stack=<unavailable>"; }
    }

    private static void CaptureFirstChance(Exception exception)
    {
        try
        {
            if (_writing) return;
            _writing = true;
            lock (Gate)
            {
                RecentFirstChance.Enqueue($"{DateTimeOffset.UtcNow:O} {FormatException(exception)}");
                while (RecentFirstChance.Count > FirstChanceLimit)
                    RecentFirstChance.Dequeue();
            }
        }
        catch { /* Logging must not change app behavior. */ }
        finally { _writing = false; }
    }

    private static string FormatException(Exception? exception)
    {
        if (exception == null) return "exception=<none>";
        var text = new StringBuilder();
        var seen = new HashSet<Exception>(ReferenceEqualityComparer.Instance);
        Append(exception, 0);
        return text.ToString();

        void Append(Exception current, int level)
        {
            if (!seen.Add(current)) return;
            text.Append("inner level ").Append(level).Append(' ')
                .Append(current.GetType().FullName).Append(": ")
                .AppendLine(Redact(current.Message));
            text.AppendLine(current.StackTrace ?? "<no stack trace>");
            if (current is AggregateException aggregate)
            {
                foreach (var inner in aggregate.InnerExceptions)
                    Append(inner, level + 1);
            }
            else if (current.InnerException != null)
                Append(current.InnerException, level + 1);
        }
    }

    private static string Redact(string message)
    {
        // Exception messages can contain user data. Keep framework wording while removing values.
        string result = Regex.Replace(message,
            "(?i)(password|passwd|secret|token|credential|authorization|x-auth|key)\\s*[:=]\\s*[^\\s,;]+",
            "$1=[redacted]");
        result = Regex.Replace(result,
            "(?i)\\b(phone(?:\\s*number)?|client\\s*(?:name|number)|lead\\s*name|notes?)\\s*[:=]\\s*[^,;\\r\\n]+",
            "$1=[redacted]");
        result = Regex.Replace(result, @"https?://[^\s]+", "[url redacted]");
        result = Regex.Replace(result, "[\"'][^\"']+[\"']", "[quoted value redacted]");
        result = Regex.Replace(result, @"\+?\d[\d\s().-]{6,}\d", "[number redacted]");
        return result;
    }

    private static void AppendLocked(string entry)
    {
        string path = PathOnThisDevice;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.AppendAllText(path, entry, Encoding.UTF8);
        if (new FileInfo(path).Length <= MaxBytes) return;
        byte[] bytes = File.ReadAllBytes(path);
        int start = Math.Max(0, bytes.Length - MaxBytes);
        while (start < bytes.Length && bytes[start] != (byte)'\n') start++;
        if (start < bytes.Length) start++;
        File.WriteAllBytes(path, bytes[start..]);
    }
}
