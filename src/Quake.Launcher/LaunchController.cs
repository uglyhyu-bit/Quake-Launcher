using System.Diagnostics;
using System.IO;

namespace Quake.Launcher;

/// <summary>
/// Owns Quake's launch validation and process-start request.
/// It intentionally uses standard Windows process creation and leaves
/// Steam/Rockstar authentication and licensing checks untouched.
/// </summary>
internal sealed class LaunchController
{
    public LaunchResult Launch(LaunchProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.ExecutablePath))
            return LaunchResult.Failed("No game executable has been selected.");

        string executablePath;
        string workingDirectory;

        try
        {
            executablePath = Path.GetFullPath(profile.ExecutablePath);
            workingDirectory = Path.GetFullPath(profile.ResolvedWorkingDirectory);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return LaunchResult.Failed($"The selected game path is invalid: {ex.Message}");
        }

        if (!File.Exists(executablePath))
            return LaunchResult.Failed("The selected game executable no longer exists.");

        if (!Directory.Exists(workingDirectory))
            return LaunchResult.Failed("The game working directory does not exist.");

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = executablePath,
                WorkingDirectory = workingDirectory,
                Arguments = profile.Arguments ?? string.Empty,
                UseShellExecute = true
            };

            var process = Process.Start(startInfo);
            return process is null
                ? LaunchResult.Failed("Windows did not return a game process.")
                : LaunchResult.Started(process);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception
                                   or InvalidOperationException
                                   or UnauthorizedAccessException
                                   or IOException)
        {
            return LaunchResult.Failed($"Windows could not start the selected file: {ex.Message}");
        }
    }
}
