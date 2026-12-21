using System.Diagnostics;
using System.IO;

namespace Quake.Launcher;

/// <summary>
/// Starts the validated compatibility runtime for a discovered GTA VI installation.
/// The selected installation root and the folder containing the game executable are
/// intentionally kept separate: many distributions place the executable in a Game subfolder.
/// </summary>
internal sealed class LaunchController
{
    public LaunchResult Launch(string executablePath, string installationFolder)
    {
        if (string.IsNullOrWhiteSpace(executablePath) || string.IsNullOrWhiteSpace(installationFolder))
            return LaunchResult.Failed("Select and analyze the GTA 6 folder first.");

        try
        {
            var gameExe = Path.GetFullPath(executablePath);
            var installationRoot = Path.GetFullPath(installationFolder);

            if (!Directory.Exists(installationRoot))
                return LaunchResult.Failed("The selected GTA 6 installation folder no longer exists.");

            if (!File.Exists(gameExe))
                return LaunchResult.Failed("The detected game executable no longer exists.");

            if (!string.Equals(Path.GetFileName(gameExe), "game_scarlett_master.exe",
                    StringComparison.OrdinalIgnoreCase))
                return LaunchResult.Failed("The compatibility runtime requires game_scarlett_master.exe.");

            // Accept nested layouts such as <installation>\\Game\\game_scarlett_master.exe,
            // but never allow discovery to launch an executable outside the selected folder.
            var relativeExecutable = Path.GetRelativePath(installationRoot, gameExe);
            if (Path.IsPathRooted(relativeExecutable)
                || relativeExecutable.Equals("..", StringComparison.Ordinal)
                || relativeExecutable.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                || relativeExecutable.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal))
                return LaunchResult.Failed("The detected executable is outside the selected GTA 6 folder.");

            var gameDirectory = Path.GetDirectoryName(gameExe);
            if (string.IsNullOrWhiteSpace(gameDirectory) || !Directory.Exists(gameDirectory))
                return LaunchResult.Failed("The folder containing the GTA 6 executable could not be resolved.");

            // VODKA's run command appends the configured game executable to LARP_GAME_DIR.
            // Therefore this must be the directory that directly contains game_scarlett_master.exe,
            // not necessarily the installation root selected in the UI.
            var runtime = VodkaRuntimeLocator.Find(gameDirectory);
            var startInfo = new ProcessStartInfo
            {
                FileName = runtime.ExecutablePath,
                WorkingDirectory = runtime.RootDirectory,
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
            startInfo.Environment["LARP_DATA_DIR"] = runtime.DataDirectory;
            startInfo.Environment["LARP_CACHE_DIR"] = runtime.CacheDirectory;
            startInfo.Environment["LARP_SHADER_REPLACE"] = runtime.ShaderReplaceDirectory;

            startInfo.ArgumentList.Add("run");
            startInfo.ArgumentList.Add(gameExe);
            startInfo.ArgumentList.Add("--execute");

            var process = Process.Start(startInfo);
            return process is null
                ? LaunchResult.Failed("Windows did not return a runtime process handle.")
                : LaunchResult.Started(process);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                   or ArgumentException or InvalidOperationException
                                   or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            return LaunchResult.Failed($"Quake could not prepare the runtime: {ex.Message}");
        }
    }
}
