using System.IO;

namespace Quake.Launcher;

internal static class GameDiscoveryService
{
    private static readonly string[] KnownRoots =
    {
        @"C:\Program Files (x86)\Steam\steamapps\common",
        @"C:\Program Files\Steam\steamapps\common",
        @"D:\SteamLibrary\steamapps\common",
        @"D:\Steam\steamapps\common",
        @"C:\Program Files\Rockstar Games",
        @"C:\Games",
        @"D:\Games"
    };

    public static string? FindGameExecutable()
    {
        foreach (var root in KnownRoots)
        {
            if (!Directory.Exists(root))
                continue;

            try
            {
                foreach (var directory in Directory.EnumerateDirectories(root))
                {
                    if (!LooksLikeGameFolder(Path.GetFileName(directory)))
                        continue;

                    var match = FindGameExecutableInFolder(directory);
                    if (match is not null)
                        return match;
                }

                if (LooksLikeGameFolder(Path.GetFileName(root)))
                {
                    var match = FindGameExecutableInFolder(root);
                    if (match is not null)
                        return match;
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

        return null;
    }

    public static string? FindGameExecutableInFolder(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            return null;

        try
        {
            var candidates = Directory
                .EnumerateFiles(directory, "*.exe", SearchOption.AllDirectories)
                .Where(file =>
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    return name.Contains("gta", StringComparison.OrdinalIgnoreCase)
                        || name.Contains("grandtheftauto", StringComparison.OrdinalIgnoreCase);
                })
                .OrderBy(file => Path.GetFileNameWithoutExtension(file)
                    .Contains("grandtheftauto", StringComparison.OrdinalIgnoreCase) ? 0 : 1);

            return candidates.FirstOrDefault();
        }
        catch (UnauthorizedAccessException) { }
        catch (IOException) { }

        return null;
    }

    private static bool LooksLikeGameFolder(string name)
    {
        var normalized = name.Replace(" ", "", StringComparison.Ordinal)
                             .Replace("_", "", StringComparison.Ordinal)
                             .Replace("-", "", StringComparison.Ordinal);

        return normalized.Contains("grandtheftauto", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("gtavi", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("gta6", StringComparison.OrdinalIgnoreCase);
    }
}