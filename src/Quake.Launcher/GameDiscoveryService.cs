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
                    var folderName = Path.GetFileName(directory);
                    if (!LooksLikeGameFolder(folderName))
                        continue;

                    var match = FindExecutableInGameFolder(directory);
                    if (match is not null)
                        return match;
                }

                if (LooksLikeGameFolder(Path.GetFileName(root)))
                {
                    var match = FindExecutableInGameFolder(root);
                    if (match is not null)
                        return match;
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }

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

    private static string? FindExecutableInGameFolder(string directory)
    {
        try
        {
            var files = Directory.EnumerateFiles(directory, "*.exe", SearchOption.TopDirectoryOnly);
            foreach (var file in files)
            {
                var name = Path.GetFileNameWithoutExtension(file);
                if (name.Contains("gta", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("grandtheftauto", StringComparison.OrdinalIgnoreCase))
                    return file;
            }

            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                foreach (var file in Directory.EnumerateFiles(child, "*.exe", SearchOption.TopDirectoryOnly))
                {
                    var name = Path.GetFileNameWithoutExtension(file);
                    if (name.Contains("gta", StringComparison.OrdinalIgnoreCase)
                        || name.Contains("grandtheftauto", StringComparison.OrdinalIgnoreCase))
                        return file;
                }
            }
        }
        catch (UnauthorizedAccessException) { }
        catch (IOException) { }

        return null;
    }
}