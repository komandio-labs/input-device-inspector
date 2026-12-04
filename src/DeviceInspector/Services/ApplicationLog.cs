using System.Globalization;
using System.IO;
using System.Text;

namespace Kontrol.DeviceInspector;

internal static class ApplicationLog
{
    private const long MaximumLogFileBytes = 2 * 1024 * 1024;
    private const int RetainedLogFiles = 10;
    private static readonly object Sync = new();
    private static readonly string LogDirectory = ApplicationDataPaths.LogsDirectory;
    private static readonly UTF8Encoding Utf8WithoutBom = new(false);

    public static string PrepareLogDirectory()
    {
        Directory.CreateDirectory(LogDirectory);
        return LogDirectory;
    }

    public static void Info(string eventName, string? details = null) => Write("INFO", eventName, details, null);

    public static void Warning(string eventName, string? details = null) => Write("WARN", eventName, details, null);

    public static void Error(string eventName, Exception exception, string? details = null) => Write("ERROR", eventName, details, exception);

    private static void Write(string level, string eventName, string? details, Exception? exception)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(LogDirectory);
                string path = GetCurrentLogPath(DateTime.UtcNow);
                var message = new StringBuilder()
                    .Append(DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture))
                    .Append(" [").Append(level).Append("] ").Append(eventName);
                if (!string.IsNullOrWhiteSpace(details)) message.Append(" | ").Append(details.Replace('\r', ' ').Replace('\n', ' '));
                if (exception is not null)
                    message.AppendLine().Append(exception.ToString().Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\n    ", StringComparison.Ordinal));
                message.AppendLine();
                File.AppendAllText(path, message.ToString(), Utf8WithoutBom);
                PruneOldLogs();
            }
        }
        catch
        {
            // Logging failures must never prevent device diagnostics from running.
        }
    }

    private static string GetCurrentLogPath(DateTime utcNow)
    {
        string stem = $"inspector-{utcNow:yyyy-MM-dd}";
        for (int sequence = 0; sequence < 100; sequence++)
        {
            string suffix = sequence == 0 ? "" : $"-{sequence:000}";
            string path = Path.Combine(LogDirectory, stem + suffix + ".log");
            if (!File.Exists(path) || new FileInfo(path).Length < MaximumLogFileBytes) return path;
        }
        return Path.Combine(LogDirectory, $"inspector-{utcNow:yyyy-MM-dd}-{Guid.NewGuid():N}.log");
    }

    private static void PruneOldLogs()
    {
        foreach (string path in Directory.EnumerateFiles(LogDirectory, "inspector-*.log")
                     .OrderByDescending(File.GetLastWriteTimeUtc)
                     .Skip(RetainedLogFiles))
        {
            try { File.Delete(path); } catch { }
        }
    }
}
