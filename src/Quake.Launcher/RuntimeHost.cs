using System.Diagnostics;
using System.IO;

namespace Quake.Launcher;

/// <summary>Runtime orchestration boundary. The current backend is VODKA.</summary>
internal sealed class RuntimeHost
{
    public LaunchResult StartCompatibilityBackend(string gameExecutable, string installationFolder)
    {
        var logFile = string.Empty;
        try
        {
            var gameExe = Path.GetFullPath(gameExecutable);
            var installRoot = Path.GetFullPath(installationFolder);
            if (!Directory.Exists(installRoot))
                return LaunchResult.Failed("The selected GTA 6 installation folder no longer exists.");
            if (!File.Exists(gameExe))
                return LaunchResult.Failed("The detected game executable no longer exists.");
            if (!string.Equals(Path.GetFileName(gameExe), "game_scarlett_master.exe", StringComparison.OrdinalIgnoreCase))
                return LaunchResult.Failed("The compatibility backend requires game_scarlett_master.exe.");

            var relative = Path.GetRelativePath(installRoot, gameExe);
            if (Path.IsPathRooted(relative)
                || relative.Equals("..", StringComparison.Ordinal)
                || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                || relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal))
                return LaunchResult.Failed("The detected executable is outside the selected GTA 6 folder.");

            var gameDirectory = Path.GetDirectoryName(gameExe);
            if (string.IsNullOrWhiteSpace(gameDirectory) || !Directory.Exists(gameDirectory))
                return LaunchResult.Failed("The folder containing the GTA 6 executable could not be resolved.");

            var backend = VodkaRuntimeLocator.Find(gameDirectory);
            var preflight = RuntimeDiagnostics.Check(gameExe, backend);
            logFile = preflight.LogFile;
            if (!preflight.CanLaunch)
            {
                var errors = string.Join(" ", preflight.Errors.Select(item => item.Message));
                RuntimeDiagnostics.Append(logFile, "Launch blocked by preflight validation.");
                return LaunchResult.Failed($"Runtime check failed: {errors} Log: {logFile}");
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = backend.ExecutablePath,
                WorkingDirectory = backend.RootDirectory,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            foreach (var key in startInfo.Environment.Keys
                         .Where(key => key.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase))
                         .ToArray())
                startInfo.Environment.Remove(key);

            startInfo.Environment["LARP_LOG"] = "info";
            startInfo.Environment["NO_COLOR"] = "1";
            startInfo.Environment["LARP_GAME_DIR"] = gameDirectory;
            startInfo.Environment["LARP_DATA_DIR"] = backend.DataDirectory;
            startInfo.Environment["LARP_CACHE_DIR"] = backend.CacheDirectory;
            startInfo.Environment["LARP_SHADER_REPLACE"] = backend.ShaderReplaceDirectory;
            startInfo.ArgumentList.Add("run");
            startInfo.ArgumentList.Add(gameExe);
            startInfo.ArgumentList.Add("--execute");

            RuntimeDiagnostics.Append(logFile, "Starting compatibility backend.");
            var process = Process.Start(startInfo);
            if (process is null)
            {
                RuntimeDiagnostics.Append(logFile, "Process.Start returned null.");
                return LaunchResult.Failed($"Windows did not return a runtime process handle. Log: {logFile}");
            }

            RuntimeDiagnostics.Append(logFile, $"Backend process started. PID={process.Id}.");
            return LaunchResult.Started(process, logFile);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                   or ArgumentException or InvalidOperationException
                                   or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            if (!string.IsNullOrWhiteSpace(logFile))
                RuntimeDiagnostics.Append(logFile, $"EXCEPTION: {ex}");
            return LaunchResult.Failed($"Quake Runtime could not prepare the compatibility backend: {ex.Message}" +
                (string.IsNullOrWhiteSpace(logFile) ? string.Empty : $" Log: {logFile}"));
        }
    }
}
