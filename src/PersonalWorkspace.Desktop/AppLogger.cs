using System.Text;

namespace PersonalWorkspace.Desktop;

internal static class AppLogger
{
    private static readonly Lock SyncRoot = new();

    public static string LogDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Aetheris",
        "logs");

    public static void CleanupOldLogs(int keepDays = 14)
    {
        try
        {
            if (!Directory.Exists(LogDirectory))
            {
                return;
            }

            var cutoff = DateTime.UtcNow.AddDays(-keepDays);
            foreach (var file in Directory.EnumerateFiles(LogDirectory, "aetheris-*.log"))
            {
                if (File.GetLastWriteTimeUtc(file) < cutoff)
                {
                    File.Delete(file);
                }
            }
        }
        catch
        {
            // Bỏ qua lỗi dọn log để không ảnh hưởng luồng chính.
        }
    }

    public static void Info(string message) => Write("INFO", message, null);

    public static void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private static void Write(string level, string message, Exception? exception)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            var logPath = Path.Combine(LogDirectory, $"aetheris-{DateTime.UtcNow:yyyy-MM-dd}.log");

            var builder = new StringBuilder();
            builder.Append('[').Append(DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz")).Append("] ");
            builder.Append('[').Append(level).Append("] ").AppendLine(message);

            if (exception is not null)
            {
                builder.AppendLine(exception.ToString());
            }

            lock (SyncRoot)
            {
                File.AppendAllText(logPath, builder.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // Không để lỗi ghi log làm sập ứng dụng.
        }
    }
}
