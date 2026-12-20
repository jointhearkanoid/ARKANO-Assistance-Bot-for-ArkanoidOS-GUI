namespace ArkanoBot.Models;

public sealed class SystemInfo
{
    public string ProductName { get; set; } = string.Empty;
    public string DisplayVersion { get; set; } = string.Empty;
    public int Build { get; set; }
    public int Ubr { get; set; }
    public string Architecture { get; set; } = string.Empty;
    public bool IsArkanoidOS { get; set; }
    public string ArkanoidTier { get; set; } = string.Empty;
    public string Processor { get; set; } = string.Empty;
    public int Cores { get; set; }
    public int Threads { get; set; }
    public double RamGB { get; set; }
    public string Graphics { get; set; } = string.Empty;
    public string SystemDrive { get; set; } = string.Empty;
    public double DiskSizeGB { get; set; }
    public double DiskFreeGB { get; set; }

    public string OsLine => $"{ProductName} {DisplayVersion}".Trim();
    public string BuildLine => Ubr > 0 ? $"Build {Build}.{Ubr} · {Architecture}" : $"Build {Build} · {Architecture}";
    public string EditionLine => IsArkanoidOS ? $"ArkanoidOS {ArkanoidTier}".Trim() : "Windows (sin ArkanoidOS)";
    public string CpuLine => Cores > 0 ? $"{Processor} · {Cores} núcleos / {Threads} hilos" : Processor;
    public string RamLine => $"{RamGB:0.#} GB";
    public string DiskLine => DiskSizeGB > 0 ? $"{SystemDrive} · {DiskFreeGB:0.#} GB libres de {DiskSizeGB:0.#} GB" : SystemDrive;
}
