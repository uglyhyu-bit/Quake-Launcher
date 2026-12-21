using System.Diagnostics;
using System.IO;

namespace Quake.Launcher;

/// <summary>
/// Hands GTA VI to the installed VODKA runtime. This is a compatibility bridge,
/// not an independent Quake game runtime.
/// </summary>
internal sealed class LaunchController
{
    public LaunchResult Launch(string executablePath, string gameFolder)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || string.IsNullOrWhiteSpace(gameFolder))
            return LaunchResult.Failed("Select and analyze the GTA 6 folder first.");

        try
        {
            var gameExe = Path.GetFullPath(executablePath);
            var selectedFolder = Path.GetFullPath(gameFolder);
            if (!File.Exists(gameExe))
                return LaunchResult.Failed("The detected game executable no longer exists.");

            if (!string.Equals(Path.GetFileName(gameExe), "game_scarlett_master.exe",
                    StringComparison.OrdinalIgnoreCase))
                return LaunchResult.Failed("VODKA compatibility mode requires game_scarlett_master.exe.");

            if (!string.Equals(Path.GetDirectoryName(gameExe), selectedFolder,
                    StringComparison.OrdinalIgnoreCase))
                return LaunchResult.Failed("The detected executable is not directly inside the selected game folder.");

            var runtime = VodkaRuntimeLocator.Find(selectedFolder);
            var startInfo = new ProcessStartInfo
            {
                FileName = runtime.ExecutablePath,
                WorkingDirectory = runtime.RootDirectory,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            // Do not let stale launcher state leak into this runtime session.
            foreach (var key in startInfo.Environment.Keys
                         .Where(key => key.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase))
                         .ToArray())
                startInfo.Environment.Remove(key);

            startInfo.Environment["LARP_LOG"] = "info";
            startInfo.Environment["NO_COLOR"] = "1";
            startInfo.Environment["LARP_GAME_DIR"] = selectedFolder;
            startInfo.Environment["LARP_DATA_DIR"] = runtime.DataDirectory;
            startInfo.Environment["LARP_CACHE_DIR"] = runtime.CacheDirectory;
            startInfo.Environment["LARP_SHADER_REPLACE"] = runtime.ShaderReplaceDirectory;

            startInfo.ArgumentList.Add("run");
            startInfo.ArgumentList.Add(gameExe);
            startInfo.ArgumentList.Add("--execute");

            var process = Process.Start(startInfo);
            return process is null
                ? LaunchResult.Failed("Windows did not return a VODKA runtime process handle.")
                : LaunchResult.Started(process);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                   or ArgumentException or InvalidOperationException
                                   or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            return LaunchResult.Failed($"Quake could not prepare the VODKA runtime: {ex.Message}");
        }
    }
}