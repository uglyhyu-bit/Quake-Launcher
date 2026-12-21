using System.IO;

namespace Quake.Launcher;

internal sealed record GameInstallationAnalysis(
    string FolderPath,
    IReadOnlyList<string> RecognizedExecutables,
    int ExecutableCount,
    int DirectoryCount,
    IReadOnlyList<string> Notes)
{
    public bool CanLaunch => RecognizedExecutables.Count == 1;
    public string? LaunchExecutable => CanLaunch ? RecognizedExecutables[0] : null;
}

internal static class GameDiscoveryService
{
    // Only well-known GTA VI executable names are eligible for automatic launch.
    // Unknown EXEs, installers, uninstallers and third-party loaders are never started.
    private static readonly HashSet<string> RecognizedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "gta6.exe",
        "gtavi.exe",
        "grandtheftautovi.exe"
    };

    private static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "redist", "redistributables", "directx", "vcredist", "support",
        "crashreporter", "crashes", "screenshots", "mods"
    };

    public static GameInstallationAnalysis AnalyzeFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
            throw new ArgumentException("A game folder must be selected.", nameof(folderPath));

        var fullPath = Path.GetFullPath(folderPath);
        if (!Directory.Exists(fullPath))
            throw new DirectoryNotFoundException("The selected game folder does not exist.");

        var recognized = new List<string>();
        var notes = new List<string>();
        var executableCount = 0;
        var directoryCount = 0;
        var pending = new Stack<string>();
        pending.Push(fullPath);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            directoryCount++;

            try
            {
                foreach (var file in Directory.EnumerateFiles(current, "*.exe", SearchOption.TopDirectoryOnly))
                {
                    executableCount++;
                    if (RecognizedNames.Contains(Path.GetFileName(file)))
                        recognized.Add(Path.GetFullPath(file));
                }

                foreach (var child in Directory.EnumerateDirectories(current, "*", SearchOption.TopDirectoryOnly))
                {
                    var name = Path.GetFileName(child);
                    if (IgnoredDirectories.Contains(name))
                        continue;
                    pending.Push(child);
                }
            }
            catch (UnauthorizedAccessException)
            {
                notes.Add($"Access denied while inspecting: {current}");
            }
            catch (IOException ex)
            {
                notes.Add($"Could not inspect {current}: {ex.Message}");
            }
        }

        recognized = recognized.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        if (recognized.Count == 0)
            notes.Add("No recognized GTA VI executable was found. No file will be launched automatically.");
        else if (recognized.Count > 1)
            notes.Add("More than one recognized executable was found. Automatic launch is disabled to avoid choosing the wrong file.");
        else
            notes.Add("One recognized GTA VI executable was found. Quake can send a standard Windows launch request.");

        return new GameInstallationAnalysis(
            fullPath,
            recognized,
            executableCount,
            directoryCount,
            notes);
    }
}