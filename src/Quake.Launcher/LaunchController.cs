using System.Diagnostics;
using System.IO;

namespace Quake.Launcher;

/// <summary>
/// Starts only the recognized executable selected by Quake's installation analysis.
/// Uses standard Windows process creation and does not bypass platform checks.
/// </summary>
internal sealed class LaunchController
{
    private static readonly HashSet<string> RecognizedExecutableNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "gta6.exe",
        "gtavi.exe",
        "grandtheftautovi.exe",
        "game_scarlett_master.exe"
    };

    public LaunchResult Launch(string executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath))
            return LaunchResult.Failed("No recognized game executable is available.");

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(executablePath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return LaunchResult.Failed($"The detected game path is invalid: {ex.Message}");
        }

        if (!File.Exists(fullPath))
            return LaunchResult.Failed("The detected game executable no longer exists.");

        var fileName = Path.GetFileName(fullPath);
        if (!RecognizedExecutableNames.Contains(fileName))
            return LaunchResult.Failed("The selected file is not on Quake's recognized GTA VI executable list.");

        var workingDirectory = Path.GetDirectoryName(fullPath);
        if (string.IsNullOrWhiteSpace(workingDirectory) || !Directory.Exists(workingDirectory))
            return LaunchResult.Failed("The game working directory does not exist.");

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fullPath,
                WorkingDirectory = workingDirectory,
                UseShellExecute = true
            };

            var process = Process.Start(startInfo);
            return process is null
                ? LaunchResult.Failed("Windows did not return a process handle.")
                : LaunchResult.Started(process);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception
                                   or InvalidOperationException
                                   or UnauthorizedAccessException
                                   or IOException)
        {
            return LaunchResult.Failed($"Windows could not start the game: {ex.Message}");
        }
    }
}