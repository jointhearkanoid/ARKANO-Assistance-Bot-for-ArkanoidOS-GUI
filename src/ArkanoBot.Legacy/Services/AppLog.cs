namespace ArkanoBot.Services;

/// <summary>Registro sencillo de la GUI en %LocalAppData%\ARKANO\GUI\Logs.</summary>
public static class AppLog
{
    private static readonly object Gate = new();
    private static readonly string LogFile;

    static AppLog()
    {
        var dir = Path.Combine(AppInfo.DataFolder, "Logs");
        Directory.CreateDirectory(dir);
        LogFile = Path.Combine(dir, $"ARKANO-GUI-Legacy_{DateTime.Now:yyyyMMdd}.log");
    }

    public static string LogFolder => Path.GetDirectoryName(LogFile)!;

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);
    public static void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex is null ? message : $"{message}: {ex}");

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                File.AppendAllText(LogFile, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // El registro nunca debe hacer caer la aplicación.
        }
    }
}
