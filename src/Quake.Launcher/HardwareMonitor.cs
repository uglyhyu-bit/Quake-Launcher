using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace Quake.Launcher;

internal sealed record HardwareSnapshot(
    string CpuUsage,
    string RamUsage,
    string GpuName,
    string GpuUsage,
    string DedicatedVram,
    string Status);

/// <summary>
/// Read-only system telemetry. NVIDIA memory values are whole-adapter usage,
/// not a per-game measurement. Missing nvidia-smi is reported rather than guessed.
/// </summary>
internal sealed class HardwareMonitor
{
    private CpuTimes? _previousCpuTimes;

    public async Task<HardwareSnapshot> ReadAsync(CancellationToken cancellationToken = default)
    {
        var cpu = ReadCpuUsage();
        var ram = ReadRamUsage();
        var gpu = await ReadNvidiaAsync(cancellationToken).ConfigureAwait(false);

        return new HardwareSnapshot(
            cpu,
            ram,
            gpu.Name,
            gpu.Usage,
            gpu.Vram,
            gpu.Status);
    }

    private string ReadCpuUsage()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user))
            return "Unavailable";

        var current = new CpuTimes(idle.ToUInt64(), kernel.ToUInt64(), user.ToUInt64());
        var previous = _previousCpuTimes;
        _previousCpuTimes = current;

        if (previous is null)
            return "Sampling…";

        var idleDelta = current.Idle - previous.Value.Idle;
        var kernelDelta = current.Kernel - previous.Value.Kernel;
        var userDelta = current.User - previous.Value.User;
        var total = kernelDelta + userDelta;

        if (total == 0 || total < idleDelta)
            return "Sampling…";

        var percent = Math.Clamp(100d * (total - idleDelta) / total, 0d, 100d);
        return $"{percent:F0}%";
    }

    private static string ReadRamUsage()
    {
        var memory = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref memory))
            return "Unavailable";

        var totalGb = memory.TotalPhysical / 1024d / 1024d / 1024d;
        var usedGb = (memory.TotalPhysical - memory.AvailablePhysical) / 1024d / 1024d / 1024d;
        return $"{usedGb:F1} / {totalGb:F1} GB";
    }

    private static async Task<(string Name, string Usage, string Vram, string Status)> ReadNvidiaAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "nvidia-smi",
                    Arguments = "--query-gpu=name,utilization.gpu,memory.used,memory.total --format=csv,noheader,nounits",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };

            if (!process.Start())
                return ("NVIDIA GPU", "Unavailable", "Unavailable", "Could not start nvidia-smi.");

            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            try
            {
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                return ("NVIDIA GPU", "Unavailable", "Unavailable", "nvidia-smi timed out.");
            }

            var output = (await outputTask.ConfigureAwait(false)).Trim();
            var error = (await errorTask.ConfigureAwait(false)).Trim();
            if (process.ExitCode != 0 || string.IsNullOrWhiteSpace(output))
                return ("NVIDIA GPU", "Unavailable", "Unavailable",
                    string.IsNullOrWhiteSpace(error) ? "NVIDIA telemetry unavailable." : error);

            var values = output.Split(',', 4).Select(value => value.Trim()).ToArray();
            if (values.Length != 4 ||
                !double.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var utilization) ||
                !double.TryParse(values[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var usedMb) ||
                !double.TryParse(values[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var totalMb))
                return ("NVIDIA GPU", "Unavailable", "Unavailable", "Unexpected nvidia-smi output.");

            var vram = $"{usedMb / 1024d:F1} / {totalMb / 1024d:F1} GB";
            return (values[0], $"{utilization:F0}%", vram, "Live • whole GPU adapter");
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return ("NVIDIA GPU", "Unavailable", "Unavailable", "nvidia-smi not found in PATH.");
        }
        catch (OperationCanceledException)
        {
            return ("NVIDIA GPU", "Unavailable", "Unavailable", "Telemetry refresh cancelled.");
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
            return ("NVIDIA GPU", "Unavailable", "Unavailable", ex.Message);
        }
    }

    private readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeFileTime
    {
        public uint Low;
        public uint High;
        public readonly ulong ToUInt64() => ((ulong)High << 32) | Low;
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
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(
        out NativeFileTime idleTime,
        out NativeFileTime kernelTime,
        out NativeFileTime userTime);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
}
