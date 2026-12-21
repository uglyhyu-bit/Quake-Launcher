using System.Diagnostics;
using System.IO;

namespace Quake.Launcher;

/// <summary>Adapter for the installed VODKA runtime. Quake's host does not depend on VODKA command details.</summary>
internal sealed class VodkaRuntimeBackend : IRuntimeBackend
{
    public string Id => "vodka";

    public RuntimeBackendConfiguration Resolve(string gameExecutable, string installationFolder)
    {
        var gameExe = Path.GetFullPath(gameExecutable);
        var installRoot = Path.GetFullPath(installationFolder);
        if (!Directory.Exists(installRoot))
            throw new DirectoryNotFoundException("The selected GTA 6 installation folder no longer exists.");
        if (!File.Exists(gameExe))
            throw new FileNotFoundException("The detected game executable no longer exists.", gameExe);
        if (!string.Equals(Path.GetFileName(gameExe), "game_scarlett_master.exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The VODKA backend requires game_scarlett_master.exe.");

        var relative = Path.GetRelativePath(installRoot, gameExe);
        if (Path.IsPathRooted(relative)
            || relative.Equals("..", StringComparison.Ordinal)
            || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("The detected executable is outside the selected GTA 6 folder.");

        var gameDirectory = Path.GetDirectoryName(gameExe);
        if (string.IsNullOrWhiteSpace(gameDirectory) || !Directory.Exists(gameDirectory))
            throw new DirectoryNotFoundException("The folder containing the GTA 6 executable could not be resolved.");

        var runtime = VodkaRuntimeLocator.Find(gameDirectory);
        return new RuntimeBackendConfiguration(runtime.ExecutablePath, runtime.RootDirectory,
            gameDirectory, runtime.DataDirectory, runtime.CacheDirectory, runtime.ShaderReplaceDirectory);
    }

    public ProcessStartInfo CreateStartInfo(string gameExecutable, RuntimeBackendConfiguration configuration)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = configuration.ExecutablePath,
            WorkingDirectory = configuration.RootDirectory,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var key in startInfo.Environment.Keys
                     .Where(key => key.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase))
                     .ToArray())
            startInfo.Environment.Remove(key);

        startInfo.Environment["LARP_LOG"] = "info";
        startInfo.Environment["NO_COLOR"] = "1";
        startInfo.Environment["LARP_GAME_DIR"] = configuration.GameDirectory;
        startInfo.Environment["LARP_DATA_DIR"] = configuration.DataDirectory;
        startInfo.Environment["LARP_CACHE_DIR"] = configuration.CacheDirectory;
        startInfo.Environment["LARP_SHADER_REPLACE"] = configuration.ShaderReplaceDirectory;
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add(Path.GetFullPath(gameExecutable));
        startInfo.ArgumentList.Add("--execute");
        return startInfo;
    }
}
