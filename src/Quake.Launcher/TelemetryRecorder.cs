using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Quake.Launcher;

/// <summary>
/// Writes system telemetry and GTA process memory/CPU data to a CSV file.
/// FPS and frame time are intentionally left blank until a reliable in-game source exists.
/// </summary>
internal sealed class TelemetryRecorder : IDisposable
{
    private StreamWriter? _writer;
    private DateTime _lastSampleUtc;
    private TimeSpan? _lastGameCpu;
    private string? _lastGameProcessId;

    public bool IsRecording => _writer is not null;
    public string? CurrentFilePath { get; private set; }

    public string Start()
    {
        if (IsRecording)
            return CurrentFilePath ?? string.Empty;

        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "QuakeLauncher",
            "Diagnostics");
        Directory.CreateDirectory(directory);

        CurrentFilePath = Path.Combine(directory, $"quake-telemetry-{DateTime.Now:yyyyMMdd-HHmmss}.csv");
        _writer = new StreamWriter(new FileStream(CurrentFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        _writer.WriteLine("timestamp_utc,cpu_total_percent,gpu_name,gpu_percent,vram_used_gb,vram_total_gb,ram_used_gb,ram_total_gb,gta_process_cpu_percent,gta_working_set_mb,gta_private_memory_mb,fps,frame_time_ms,diagnosis");
        _writer.Flush();
        _lastSampleUtc = DateTime.UtcNow;
        _lastGameCpu = null;
        _lastGameProcessId = null;
        return CurrentFilePath;
    }

    public void Record(HardwareSnapshot snapshot)
    {
        if (_writer is null)
            return;

        var now = DateTime.UtcNow;
        var elapsed = Math.Max((now - _lastSampleUtc).TotalSeconds, 0.001);
        _lastSampleUtc = now;

        var cpuTotal = ParsePercent(snapshot.CpuUsage);
        var gpu = ParsePercent(snapshot.GpuUsage);
        var (vramUsed, vramTotal) = ParsePair(snapshot.DedicatedVram);
        var (ramUsed, ramTotal) = ParsePair(snapshot.RamUsage);
        var game = ReadGameProcess(elapsed);
        var diagnosis = BuildDiagnosis(gpu, vramUsed, vramTotal, ramUsed, ramTotal);

        var fields = new[]
        {
            now.ToString("O", CultureInfo.InvariantCulture),
            Number(cpuTotal),
            snapshot.GpuName,
            Number(gpu),
            Number(vramUsed),
            Number(vramTotal),
            Number(ramUsed),
            Number(ramTotal),
            Number(game.CpuPercent),
            Number(game.WorkingSetMb),
            Number(game.PrivateMb),
            string.Empty,
            string.Empty,
            diagnosis
        };

        _writer.WriteLine(string.Join(",", fields.Select(Csv)));
        _writer.Flush();
    }

    public void Stop()
    {
        _writer?.Flush();
        _writer?.Dispose();
        _writer = null;
        _lastGameCpu = null;
        _lastGameProcessId = null;
    }

    public void Dispose() => Stop();

    private (double? CpuPercent, double? WorkingSetMb, double? PrivateMb) ReadGameProcess(double elapsedSeconds)
    {
        try
        {
            using var process = Process.GetProcessesByName("game_scarlett_master")
                .FirstOrDefault();
            if (process is null)
            {
                _lastGameCpu = null;
                _lastGameProcessId = null;
                return (null, null, null);
            }

            var cpuTime = process.TotalProcessorTime;
            var id = process.Id.ToString(CultureInfo.InvariantCulture);
            double? cpuPercent = null;
            if (_lastGameCpu.HasValue && _lastGameProcessId == id)
            {
                cpuPercent = Math.Clamp(
                    (cpuTime - _lastGameCpu.Value).TotalSeconds /
                    (elapsedSeconds * Environment.ProcessorCount) * 100d,
                    0d, 100d);
            }

            _lastGameCpu = cpuTime;
            _lastGameProcessId = id;
            return (cpuPercent, process.WorkingSet64 / 1024d / 1024d,
                process.PrivateMemorySize64 / 1024d / 1024d);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            _lastGameCpu = null;
            _lastGameProcessId = null;
            return (null, null, null);
        }
    }

    private static string BuildDiagnosis(double? gpu, double? vramUsed, double? vramTotal,
        double? ramUsed, double? ramTotal)
    {
        var warnings = new List<string>();
        if (gpu >= 95) warnings.Add("GPU_NEAR_LIMIT");
        if (vramUsed.HasValue && vramTotal > 0 && vramUsed / vramTotal >= 0.90)
            warnings.Add("VRAM_HIGH");
        if (ramUsed.HasValue && ramTotal > 0 && ramUsed / ramTotal >= 0.90)
            warnings.Add("RAM_HIGH");
        return warnings.Count == 0 ? "NO_THRESHOLD_ALERT" : string.Join("|", warnings);
    }

    private static double? ParsePercent(string value)
    {
        var numeric = value.Replace("%", string.Empty, StringComparison.Ordinal).Trim();
        return double.TryParse(numeric, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
            ? result : null;
    }

    private static (double? Used, double? Total) ParsePair(string value)
    {
        var parts = value.Replace("GB", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Split('/', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 ||
            !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var used) ||
            !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var total))
            return (null, null);
        return (used, total);
    }

    private static string Number(double? value) =>
        value?.ToString("F2", CultureInfo.InvariantCulture) ?? string.Empty;

    private static string Csv(string value) =>
        value.Contains(',') || value.Contains('"') || value.Contains('\r') || value.Contains('\n')
            ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : value;
}
