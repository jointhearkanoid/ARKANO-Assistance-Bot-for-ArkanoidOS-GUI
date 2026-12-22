using Microsoft.Win32;

namespace ArkanoBot.Services;

/// <summary>
/// Versión de Windows y de .NET Framework, leídas sin PowerShell: se muestran en el diagnóstico aunque
/// el motor del bot no haya podido arrancar.
/// </summary>
public static class OsInfo
{
    private const string CurrentVersionKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";

    /// <summary>Versión del núcleo (6.1 = Windows 7, 6.3 = Windows 8.1, 10.0 = Windows 10/11).</summary>
    public static Version Kernel { get; } = Environment.OSVersion.Version;

    public static bool IsWindows7 => Kernel.Major == 6 && Kernel.Minor == 1;
    public static bool IsWindows81 => Kernel.Major == 6 && Kernel.Minor == 3;
    public static bool IsWindows10OrNewer => Kernel.Major >= 10;

    public static int Build { get; } = ReadInt(CurrentVersionKey, "CurrentBuildNumber", Kernel.Build);

    public static string ProductName { get; } = ReadString(CurrentVersionKey, "ProductName") is { Length: > 0 } name
        // Windows 11 sigue diciendo "Windows 10" en ProductName: se corrige por el número de compilación.
        ? (Build >= 22000 ? name.Replace("Windows 10", "Windows 11") : name)
        : $"Windows {Kernel}";

    public static string ServicePack { get; } = Environment.OSVersion.ServicePack;

    public static string Architecture => Environment.Is64BitOperatingSystem ? L.T("64 bits") : L.T("32 bits");

    public static string Summary => string.Join(" · ", new[]
    {
        ProductName, ServicePack, L.F("compilación {0}", Build), Architecture,
    }.Where(s => !string.IsNullOrWhiteSpace(s)));

    /// <summary>.NET Framework instalado, según la clave Release (528040 o más = 4.8).</summary>
    public static string DotNetFramework
    {
        get
        {
            var release = ReadInt(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", "Release", 0);
            var name = release switch
            {
                >= 533320 => "4.8.1",
                >= 528040 => "4.8",
                >= 461808 => "4.7.2",
                >= 461308 => "4.7.1",
                >= 460798 => "4.7",
                _ => L.T("anterior a 4.7"),
            };
            return $".NET Framework {name} (release {release}) · CLR {Environment.Version}";
        }
    }

    private static string? ReadString(string key, string name)
    {
        try
        {
            using var hive = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
            using var sub = hive.OpenSubKey(key);
            return sub?.GetValue(name)?.ToString();
        }
        catch
        {
            return null;
        }
    }

    private static int ReadInt(string key, string name, int fallback) =>
        int.TryParse(ReadString(key, name), out var value) ? value : fallback;
}
