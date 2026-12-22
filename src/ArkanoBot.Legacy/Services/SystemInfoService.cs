using ArkanoBot.Models;

namespace ArkanoBot.Services;

/// <summary>
/// Datos del equipo leídos por el motor del bot (edición de ArkanoidOS, build, hardware). Se consultan
/// con Get-WmiObject, que existe en todas las versiones de Windows PowerShell; los datos no salen del equipo.
/// </summary>
public static class SystemInfoService
{
    private const string CollectScript = """
        $si = (Get-ArkanoContext).SystemInfo
        $cpu = Get-WmiObject Win32_Processor -ErrorAction SilentlyContinue | Select-Object -First 1
        $cs = Get-WmiObject Win32_ComputerSystem -ErrorAction SilentlyContinue
        $gpus = @(Get-WmiObject Win32_VideoController -ErrorAction SilentlyContinue | ForEach-Object { $_.Name })
        $disk = Get-WmiObject Win32_LogicalDisk -Filter ("DeviceID='{0}'" -f $env:SystemDrive) -ErrorAction SilentlyContinue
        New-Object PSObject -Property @{
            ProductName    = $si.ProductName
            DisplayVersion = [string]$si.DisplayVersion
            Build          = $si.Build
            Ubr            = $si.UBR
            Architecture   = $si.Architecture
            IsArkanoidOS   = $si.IsArkanoidOS
            ArkanoidTier   = $si.ArkanoidTier
            Processor      = if ($cpu) { $cpu.Name.Trim() } else { '' }
            Cores          = if ($cpu) { [int]$cpu.NumberOfCores } else { 0 }
            Threads        = if ($cpu) { [int]$cpu.NumberOfLogicalProcessors } else { 0 }
            RamGB          = if ($cs) { [Math]::Round($cs.TotalPhysicalMemory / 1GB, 1) } else { 0 }
            Graphics       = ($gpus -join ' | ')
            SystemDrive    = $env:SystemDrive
            DiskSizeGB     = if ($disk) { [Math]::Round($disk.Size / 1GB, 1) } else { 0 }
            DiskFreeGB     = if ($disk) { [Math]::Round($disk.FreeSpace / 1GB, 1) } else { 0 }
        }
        """;

    public static async Task<SystemInfo> GetAsync()
    {
        var output = await ArkanoBotService.Instance.InvokeScriptAsync(CollectScript).ConfigureAwait(false);
        var obj = output.LastOrDefault() ?? throw new ArkanoBotException(L.T("No se pudieron obtener los datos del equipo."));
        return new SystemInfo
        {
            ProductName = obj.Str("ProductName"),
            DisplayVersion = obj.Str("DisplayVersion"),
            Build = obj.Int("Build"),
            Ubr = obj.Int("Ubr"),
            Architecture = obj.Str("Architecture"),
            IsArkanoidOS = obj.Bool("IsArkanoidOS"),
            ArkanoidTier = obj.Str("ArkanoidTier"),
            Processor = obj.Str("Processor"),
            Cores = obj.Int("Cores"),
            Threads = obj.Int("Threads"),
            RamGB = obj.Double("RamGB"),
            Graphics = obj.Str("Graphics"),
            SystemDrive = obj.Str("SystemDrive"),
            DiskSizeGB = obj.Double("DiskSizeGB"),
            DiskFreeGB = obj.Double("DiskFreeGB"),
        };
    }
}
