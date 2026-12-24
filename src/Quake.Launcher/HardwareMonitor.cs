using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace Quake.Launcher;

internal sealed record HardwareSnapshot(
    double CpuPercent,
    double RamUsedGiB,
    double RamTotalGiB,
    string GpuName,
    double? VramUsedMiB,
    double? VramTotalMiB,
    double? GpuPercent,
    string GpuStatus);

/// <summary>
/// Read-only telemetry. This class observes Windows/NVIDIA counters and never changes
/// game settings, clocks, power limits, or driver state.
/// </summary>
internal static class HardwareMonitor
{
    private static readonly object CpuLock = new();
    private static ulong _lastIdle;
    private static ulong _lastKernel;
    private static ulong _lastUser;
    private static bool _hasCpuSample;

    public static HardwareSnapshot Read()
    {
        var cpu = ReadCpuPercent();
        var (ramUsed, ramTotal) = ReadMemory();
        var gpu = ReadNvidiaTelemetry();

        return new HardwareSnapshot(
            cpu,
            ramUsed,
            ramTotal,
            gpu.Name,
            gpu.UsedMiB,
            gpu.TotalMiB,
            gpu.Utilization,
            gpu.Status);
    }

    private static double ReadCpuPercent()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user))
            return 0;

        var idleNow = ToUInt64(idle);
        var kernelNow = ToUInt64(kernel);
        var userNow = ToUInt64(user);

        lock (CpuLock)
        {
            if (!_hasCpuSample)
            {
                _lastIdle = idleNow;
                _lastKernel = kernelNow;
                _lastUser = userNow;
                _hasCpuSample = true;
                return 0;
            }

            var idleDelta = idleNow - _lastIdle;
            var kernelDelta = kernelNow - _lastKernel;
            var userDelta = userNow - _lastUser;
            _lastIdle = idleNow;
            _lastKernel = kernelNow;
            _lastUser = userNow;

            var total = kernelDelta + userDelta;
            if (total == 0) return 0;
            var busy = total > idleDelta ? total - idleDelta : 0;
            return Math.Clamp(busy * 100.0 / total, 0, 100);
        }
    }

    private static (double UsedGiB, double TotalGiB) ReadMemory()
    {
        var memory = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref memory))
            return (0, 0);

        const double gib = 1024d * 1024d * 1024d;
        var total = memory.TotalPhysical / gib;
        var used = (memory.TotalPhysical - memory.AvailablePhysical) / gib;
        return (used, total);
    }

    private static (string Name, double? UsedMiB, double? TotalMiB, double? Utilization, string Status)
        ReadNvidiaTelemetry()
    {
        var executable = FindNvidiaSmi();
        if (executable is null)
            return ("NVIDIA telemetry unavailable", null, null, null,
                "nvidia-smi was not found. Install/update the NVIDIA driver package.");

        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = "--query-gpu=name,memory.used,memory.total,utilization.gpu --format=csv,noheader,nounits",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            if (!process.Start())
                return ("NVIDIA GPU", null, null, null, "Could not start NVIDIA telemetry.");

            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(1800))
            {
                try { process.Kill(true); } catch (InvalidOperationException) { }
                return ("NVIDIA GPU", null, null, null, "NVIDIA telemetry timed out.");
            }

            var output = outputTask.GetAwaiter().GetResult().Trim();
            var error = errorTask.GetAwaiter().GetResult().Trim();
            if (process.ExitCode != 0 || string.IsNullOrWhiteSpace(output))
                return ("NVIDIA GPU", null, null, null,
                    string.IsNullOrWhiteSpace(error) ? "NVIDIA telemetry returned no data." : error);

            var values = output.Split(',').Select(x => x.Trim()).ToArray();
            if (values.Length < 4)
                return ("NVIDIA GPU", null, null, null, "Unexpected NVIDIA telemetry format.");

            return (
                values[0],
                ParseNumber(values[1]),
                ParseNumber(values[2]),
                ParseNumber(values[3]),
                "Live data from NVIDIA driver");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                   or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return ("NVIDIA GPU", null, null, null, $"NVIDIA telemetry unavailable: {ex.Message}");
        }
    }

    private static string? FindNvidiaSmi()
    {
        var candidates = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "NVIDIA Corporation", "NVSMI", "nvidia-smi.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "NVIDIA Corporation", "NVSMI", "nvidia-smi.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvidia-smi.exe")
        };

        return candidates.FirstOrDefault(File.Exists) ?? "nvidia-smi.exe";
    }

    private static double? ParseNumber(string value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;

    private static ulong ToUInt64(FileTime value) =>
        ((ulong)value.High << 32) | value.Low;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
