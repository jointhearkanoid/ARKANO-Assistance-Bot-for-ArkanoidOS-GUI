using Microsoft.Win32;

namespace ArkanoBot.Services;

/// <summary>
/// Comprueba en el Registro qué Windows PowerShell hay instalado, sin cargar System.Management.Automation.
/// Windows 8.1 trae la 4.0; Windows 7 trae la 2.0, que no sirve (corre sobre .NET 2.0/3.5), y necesita
/// Windows Management Framework 3.0 o posterior (se recomienda la 5.1).
/// </summary>
public static class PowerShellRuntime
{
    public const string MissingMessage =
        "ARKANO necesita Windows PowerShell 3.0 o posterior y este equipo no lo tiene. " +
        "En Windows 7 SP1, instala Windows Management Framework 5.1 (KB3191566) desde el sitio de Microsoft y reinicia.";

    /// <summary>Versión instalada (p. ej. "5.1.14409.1005"), o null si sólo existe PowerShell 2.0 o ninguno.</summary>
    public static string? InstalledVersion { get; } = Read();

    public static bool IsSupportedInstalled =>
        Version.TryParse(InstalledVersion, out var v) && v.Major >= 3;

    private static string? Read()
    {
        try
        {
            using var hive = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default);
            using var key = hive.OpenSubKey(@"SOFTWARE\Microsoft\PowerShell\3\PowerShellEngine");
            return key?.GetValue("PowerShellVersion")?.ToString();
        }
        catch
        {
            return null;
        }
    }
}
