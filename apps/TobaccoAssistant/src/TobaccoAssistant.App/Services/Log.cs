namespace TobaccoAssistant.App.Services;

/// <summary>Простой файловый журнал ошибок (app.log в папке данных).</summary>
public static class Log
{
    private static readonly object Gate = new();
    public static string? Path { get; set; }

    public static void Info(string message) => Write("INFO", message, null);
    public static void Error(string message, Exception? ex = null) => Write("ERROR", message, ex);

    private static void Write(string level, string message, Exception? ex)
    {
        try
        {
            if (Path is null) return;
            lock (Gate)
            {
                var fi = new FileInfo(Path);
                if (fi.Exists && fi.Length > 2_000_000) fi.Delete(); // не даём журналу разрастись
                File.AppendAllText(Path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}{(ex is null ? "" : Environment.NewLine + ex)}{Environment.NewLine}");
            }
        }
        catch
        {
            // журнал не должен ронять приложение
        }
    }
}
