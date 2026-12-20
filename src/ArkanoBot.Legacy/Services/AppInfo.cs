using System.Reflection;

namespace ArkanoBot.Services;

public static class AppInfo
{
    public static string Version { get; } =
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "1.0.0";

    public static string ShortVersion
    {
        get
        {
            var parts = Version.Split('.');
            return parts.Length >= 2 ? $"{parts[0]}.{parts[1]}" : Version;
        }
    }

    /// <summary>Carpeta de datos de la GUI: %LocalAppData%\ARKANO\GUI (la misma que usa la versión WinUI).</summary>
    public static string DataFolder { get; } = CreateFolder(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ARKANO", "GUI"));

    /// <summary>Carpeta del motor del bot que viaja con la app.</summary>
    public static string BotFolder { get; } = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Bot");

    private static string CreateFolder(string path)
    {
        Directory.CreateDirectory(path);
        return path;
    }
}
