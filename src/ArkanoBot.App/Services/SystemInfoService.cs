using System.Management.Automation;
using System.Text.Json;
using ArkanoBot.Models;

namespace ArkanoBot.Services;

/// <summary>
/// Datos del equipo que ARKANO usa para adaptar sus opciones (edición de ArkanoidOS, build, hardware).
/// Como promete la última pantalla del asistente de bienvenida: los datos NO se envían a ningún sitio,
/// se guardan sólo en este equipo y se vuelven a recopilar cada hora (la desinstalación los borra).
/// </summary>
public static class SystemInfoService
{
    private static readonly string CacheFile = Path.Combine(AppInfo.DataFolder, "systeminfo.json");
    private static readonly TimeSpan MaxAge = TimeSpan.FromHours(1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private const string CollectScript = """
        $si = (Get-ArkanoContext).SystemInfo
        $cpu = Get-CimInstance Win32_Processor -ErrorAction SilentlyContinue | Select-Object -First 1
        $cs = Get-CimInstance Win32_ComputerSystem -ErrorAction SilentlyContinue
        $gpus = @(Get-CimInstance Win32_VideoController -ErrorAction SilentlyContinue | ForEach-Object { $_.Name })
        $disk = Get-CimInstance Win32_LogicalDisk -Filter ("DeviceID='{0}'" -f $env:SystemDrive) -ErrorAction SilentlyContinue
        [pscustomobject]@{
            ProductName    = $si.ProductName
            DisplayVersion = [string]$si.DisplayVersion
            Build          = $si.Build
            Ubr            = $si.UBR
            Architecture   = $si.Architecture
            IsArkanoidOS   = $si.IsArkanoidOS
            ArkanoidTier   = $si.ArkanoidTier
            ArkanoidOem    = $si.ArkanoidOEM
            Processor      = if ($cpu) { $cpu.Name.Trim() } else { '' }
            Cores          = if ($cpu) { [int]$cpu.NumberOfCores } else { 0 }
            Threads        = if ($cpu) { [int]$cpu.NumberOfLogicalProcessors } else { 0 }
            RamGB          = if ($cs) { [Math]::Round($cs.TotalPhysicalMemory / 1GB, 1) } else { 0 }
            Graphics       = ($gpus -join ' | ')
            SystemDrive    = $env:SystemDrive
            DiskSizeGB     = if ($disk) { [Math]::Round($disk.Size / 1GB, 1) } else { 0 }
            DiskFreeGB     = if ($disk) { [Math]::Round($disk.FreeSpace / 1GB, 1) } else { 0 }
            ComputerModel  = if ($cs) { ('{0} {1}' -f $cs.Manufacturer, $cs.Model).Trim() } else { '' }
        }
        """;

    /// <summary>Devuelve los datos en caché si tienen menos de 1 hora; si no, los recopila de nuevo.</summary>
    public static async Task<SystemInfo> GetAsync(bool forceRefresh = false)
    {
        if (!forceRefresh && TryLoadCache(out var cached))
        {
            return cached;
        }
        var info = await CollectAsync().ConfigureAwait(false);
        try
        {
            File.WriteAllText(CacheFile, JsonSerializer.Serialize(info, JsonOptions));
        }
        catch (Exception ex)
        {
            AppLog.Warn($"No se pudo guardar la caché de datos del equipo: {ex.Message}");
        }
        return info;
    }

    public static void ClearCache()
    {
        try { File.Delete(CacheFile); } catch { /* sin caché que borrar */ }
    }

    private static async Task<SystemInfo> CollectAsync()
    {
        var output = await ArkanoBotService.Instance
            .InvokeAsync("Invoke-Expression", new Dictionary<string, object> { ["Command"] = CollectScript })
            .ConfigureAwait(false);
        var obj = output.LastOrDefault() ?? throw new ArkanoBotException(L.T("No se pudieron obtener los datos del equipo."));

        string S(string name) => obj.Properties[name]?.Value?.ToString() ?? string.Empty;
        double D(string name) { try { return Convert.ToDouble(obj.Properties[name]?.Value ?? 0); } catch { return 0; } }
        int I(string name) { try { return Convert.ToInt32(obj.Properties[name]?.Value ?? 0); } catch { return 0; } }

        return new SystemInfo
        {
            CollectedAt = DateTimeOffset.Now,
            ProductName = S("ProductName"),
            DisplayVersion = S("DisplayVersion"),
            Build = I("Build"),
            Ubr = I("Ubr"),
            Architecture = S("Architecture"),
            IsArkanoidOS = obj.Properties["IsArkanoidOS"]?.Value is true,
            ArkanoidTier = S("ArkanoidTier"),
            ArkanoidOem = S("ArkanoidOem"),
            Processor = S("Processor"),
            Cores = I("Cores"),
            Threads = I("Threads"),
            RamGB = D("RamGB"),
            Graphics = S("Graphics"),
            SystemDrive = S("SystemDrive"),
            DiskSizeGB = D("DiskSizeGB"),
            DiskFreeGB = D("DiskFreeGB"),
            ComputerModel = S("ComputerModel"),
        };
    }

    private static bool TryLoadCache(out SystemInfo info)
    {
        info = null!;
        try
        {
            if (!File.Exists(CacheFile))
            {
                return false;
            }
            var loaded = JsonSerializer.Deserialize<SystemInfo>(File.ReadAllText(CacheFile));
            if (loaded is null || DateTimeOffset.Now - loaded.CollectedAt > MaxAge)
            {
                return false;
            }
            info = loaded;
            return true;
        }
        catch
        {
            return false;
        }
    }
}
