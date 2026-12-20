using System.Runtime.InteropServices;

namespace ArkanoBot.Services;

/// <summary>
/// Lecturas en vivo del equipo (uso de CPU, memoria y disco del sistema) con las API de Windows, sin pasar
/// por PowerShell. GetSystemTimes y GlobalMemoryStatusEx existen desde Windows XP SP1.
/// </summary>
public sealed class SystemMetrics
{
    private ulong _lastIdle, _lastKernel, _lastUser;

    public double CpuPercent { get; private set; }
    public double MemoryPercent { get; private set; }
    public double MemoryUsedGB { get; private set; }
    public double MemoryTotalGB { get; private set; }
    public double DiskPercent { get; private set; }
    public double DiskFreeGB { get; private set; }
    public double DiskTotalGB { get; private set; }
    public string SystemDrive { get; } = Path.GetPathRoot(Environment.SystemDirectory)?.TrimEnd('\\') ?? "C:";

    public void Update()
    {
        // CPU: proporción de tiempo no ocioso desde la lectura anterior.
        if (GetSystemTimes(out var idle, out var kernel, out var user))
        {
            ulong i = idle.Value, k = kernel.Value, u = user.Value;
            if (_lastKernel != 0)
            {
                var total = (k - _lastKernel) + (u - _lastUser);   // el tiempo de kernel incluye el ocioso
                var idleDelta = i - _lastIdle;
                if (total > 0)
                {
                    CpuPercent = Clamp(100.0 * (total - idleDelta) / total);
                }
            }
            (_lastIdle, _lastKernel, _lastUser) = (i, k, u);
        }

        var memory = new MemoryStatusEx { Length = (uint)Marshal.SizeOf(typeof(MemoryStatusEx)) };
        if (GlobalMemoryStatusEx(ref memory))
        {
            MemoryTotalGB = memory.TotalPhys / 1073741824.0;
            MemoryUsedGB = (memory.TotalPhys - memory.AvailPhys) / 1073741824.0;
            MemoryPercent = memory.TotalPhys == 0 ? 0 : 100.0 * (memory.TotalPhys - memory.AvailPhys) / memory.TotalPhys;
        }

        try
        {
            var drive = new DriveInfo(SystemDrive);
            DiskTotalGB = drive.TotalSize / 1073741824.0;
            DiskFreeGB = drive.AvailableFreeSpace / 1073741824.0;
            DiskPercent = drive.TotalSize == 0 ? 0 : 100.0 * (drive.TotalSize - drive.TotalFreeSpace) / drive.TotalSize;
        }
        catch (IOException)
        {
        }
    }

    private static double Clamp(double value) => value < 0 ? 0 : value > 100 ? 100 : value;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;
        public readonly ulong Value => ((ulong)High << 32) | Low;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
