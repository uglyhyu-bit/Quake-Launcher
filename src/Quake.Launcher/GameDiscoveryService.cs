using System.IO;

namespace Quake.Launcher;

internal sealed record LaunchCandidate(string Path, string Type, int Score, string Reason);

internal sealed record GameInstallationAnalysis(
    string FolderPath,
    IReadOnlyList<string> RecognizedExecutables,
    IReadOnlyList<LaunchCandidate> Candidates,
    int ExecutableCount,
    int ScriptCount,
    int ShortcutCount,
    int MetadataCount,
    int DirectoryCount,
    IReadOnlyList<string> Notes)
{
    // Only a uniquely identified GTA executable is currently eligible for direct launch.
    public bool CanLaunch => RecognizedExecutables.Count == 1;
    public string? LaunchExecutable => CanLaunch ? RecognizedExecutables[0] : null;
}

internal static class GameDiscoveryService
{
    private static readonly HashSet<string> RecognizedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "gta6.exe", "gtavi.exe", "grandtheftautovi.exe", "game_scarlett_master.exe"
    };

    private static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "redist", "redistributables", "directx", "vcredist", "support",
        "crashreporter", "crashes", "screenshots", "mods"
    };

    private static readonly HashSet<string> ScriptExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".bat", ".cmd"
    };

    private static readonly HashSet<string> ShortcutExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".lnk", ".url"
    };

    private static readonly HashSet<string> MetadataExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".ini", ".json", ".xml", ".vdf", ".manifest", ".config", ".toml"
    };

    public static GameInstallationAnalysis AnalyzeFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath))
            throw new ArgumentException("A game folder must be selected.", nameof(folderPath));

        var fullPath = Path.GetFullPath(folderPath);
        if (!Directory.Exists(fullPath))
            throw new DirectoryNotFoundException("The selected game folder does not exist.");

        var recognized = new List<string>();
        var candidates = new List<LaunchCandidate>();
        var notes = new List<string>();
        var executableCount = 0;
        var scriptCount = 0;
        var shortcutCount = 0;
        var metadataCount = 0;
        var directoryCount = 0;
        var pending = new Stack<string>();
        pending.Push(fullPath);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            directoryCount++;

            try
            {
                foreach (var file in Directory.EnumerateFiles(current, "*", SearchOption.TopDirectoryOnly))
                {
                    var extension = Path.GetExtension(file);
                    var name = Path.GetFileName(file);
                    var fullFilePath = Path.GetFullPath(file);

                    if (extension.Equals(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        executableCount++;
                        var isKnownGameExe = RecognizedNames.Contains(name);
                        var score = ScoreName(name, current, fullPath, isKnownGameExe);
                        if (isKnownGameExe)
                            recognized.Add(fullFilePath);

                        if (isKnownGameExe || score >= 20)
                            candidates.Add(new LaunchCandidate(fullFilePath, "EXE", isKnownGameExe ? 100 : score,
                                isKnownGameExe ? "Recognized GTA VI game executable name" : "Name/path resembles a game or launcher component"));
                    }
                    else if (ScriptExtensions.Contains(extension))
                    {
                        scriptCount++;
                        var score = ScoreName(name, current, fullPath, false);
                        if (score >= 20)
                            candidates.Add(new LaunchCandidate(fullFilePath, extension.TrimStart('.').ToUpperInvariant(),
                                score, "Potential startup script; inspected as metadata only"));
                    }
                    else if (ShortcutExtensions.Contains(extension))
                    {
                        shortcutCount++;
                        var score = ScoreName(name, current, fullPath, false);
                        if (score >= 10)
                            candidates.Add(new LaunchCandidate(fullFilePath, extension.TrimStart('.').ToUpperInvariant(),
                                score, "Potential shortcut; target is not executed or followed automatically"));
                    }
                    else if (MetadataExtensions.Contains(extension))
                    {
                        metadataCount++;
                    }
                }

                foreach (var child in Directory.EnumerateDirectories(current, "*", SearchOption.TopDirectoryOnly))
                {
                    if (!IgnoredDirectories.Contains(Path.GetFileName(child)))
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
        candidates = candidates
            .GroupBy(c => c.Path, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(c => c.Score).First())
            .OrderByDescending(c => c.Score)
            .ThenBy(c => c.Path, StringComparer.OrdinalIgnoreCase)
            .Take(30)
            .ToList();

        if (recognized.Count == 0)
            notes.Add("No recognized GTA VI game executable name was found. Smart Discovery lists possible launch components, but will not run unknown files.");
        else if (recognized.Count > 1)
            notes.Add("Multiple recognized GTA VI executable names were found. Direct launch is disabled until the entry point is unambiguous.");
        else
            notes.Add("One recognized GTA VI game executable was found. Only this executable is eligible for direct launch.");

        notes.Add("Scripts, shortcuts and unknown executables are inventory-only. Quake does not execute them automatically.");

        return new GameInstallationAnalysis(fullPath, recognized, candidates, executableCount,
            scriptCount, shortcutCount, metadataCount, directoryCount, notes);
    }

    private static int ScoreName(string fileName, string directory, string root, bool known)
    {
        if (known) return 100;
        var text = (fileName + " " + Path.GetRelativePath(root, directory)).ToLowerInvariant();
        var score = 0;
        if (text.Contains("gta") || text.Contains("grand theft auto") || text.Contains("gtavi")) score += 35;
        if (text.Contains("launch") || text.Contains("start") || text.Contains("play")) score += 25;
        if (text.Contains("game") || text.Contains("client") || text.Contains("bootstrap")) score += 15;
        return score;
    }
}