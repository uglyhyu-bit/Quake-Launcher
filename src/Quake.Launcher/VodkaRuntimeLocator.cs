using System.IO;
using System.Text.Json;

namespace Quake.Launcher;

internal sealed record VodkaRuntime(string ExecutablePath, string RootDirectory,
    string DataDirectory, string CacheDirectory, string ShaderReplaceDirectory);

internal static class VodkaRuntimeLocator
{
    private const string RuntimeName = "vodka.exe";
    private const string GameName = "game_scarlett_master.exe";

    public static VodkaRuntime Find(string gameFolder)
    {
        if (string.IsNullOrWhiteSpace(gameFolder) || !Directory.Exists(gameFolder))
            throw new DirectoryNotFoundException("The selected GTA 6 folder does not exist.");

        var gameExe = Path.Combine(gameFolder, GameName);
        if (!File.Exists(gameExe))
            throw new FileNotFoundException($"The selected folder does not contain {GameName}.", gameExe);

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var vodkaBase = Path.Combine(appData, "VODKA");
        if (!Directory.Exists(vodkaBase))
            throw new DirectoryNotFoundException($"VODKA settings folder was not found: {vodkaBase}");

        string? runtimePath = null;
        string? dataPath = null;
        string? cachePath = null;
        string? shaderPath = null;

        foreach (var configPath in EnumerateConfigFiles(vodkaBase))
        {
            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(configPath));
                if (!document.RootElement.TryGetProperty("paths", out var paths))
                    continue;

                runtimePath ??= ReadPath(paths, "larpExe");
                dataPath ??= ReadPath(paths, "dataDir");
                cachePath ??= ReadPath(paths, "cacheDir");
                shaderPath ??= ReadPath(paths, "shaderReplace");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                // Ignore unrelated or incomplete config files and keep searching.
            }
        }

        if (!IsVodkaExecutable(runtimePath))
            runtimePath = EnumerateFiles(vodkaBase, RuntimeName).FirstOrDefault(IsVodkaExecutable);

        if (!IsVodkaExecutable(runtimePath))
            throw new FileNotFoundException(
                $"Could not find {RuntimeName}. Quake checked the VODKA settings folder: {vodkaBase}");

        var resolvedRuntimePath = Path.GetFullPath(runtimePath!);
        var root = Path.GetDirectoryName(resolvedRuntimePath)!;
        if (string.IsNullOrWhiteSpace(shaderPath) || !Directory.Exists(shaderPath))
            shaderPath = Path.Combine(root, "shader-replace");

        if (!Directory.Exists(shaderPath))
            throw new DirectoryNotFoundException(
                $"VODKA runtime was found, but its shader-replace folder is missing: {shaderPath}. Extract the complete VODKA archive.");

        dataPath = ValidDirectoryOrFallback(dataPath, Path.Combine(root, "data"));
        cachePath = ValidDirectoryOrFallback(cachePath, Path.Combine(root, "cache"));

        Directory.CreateDirectory(dataPath);
        Directory.CreateDirectory(cachePath);

        return new VodkaRuntime(resolvedRuntimePath, root,
            Path.GetFullPath(dataPath), Path.GetFullPath(cachePath), Path.GetFullPath(shaderPath));
    }

    private static IEnumerable<string> EnumerateConfigFiles(string root)
    {
        var known = new[]
        {
            Path.Combine(root, "launcher-config.json"),
            Path.Combine(root, "data", "launcher-config.json")
        };

        foreach (var path in known)
            if (File.Exists(path))
                yield return path;

        foreach (var path in EnumerateFiles(root, "launcher-config.json").Take(32))
            if (!known.Contains(path, StringComparer.OrdinalIgnoreCase))
                yield return path;
    }

    private static IEnumerable<string> EnumerateFiles(string root, string fileName)
    {
        var pending = new Stack<string>();
        pending.Push(root);

        while (pending.Count > 0)
        {
            var current = pending.Pop();
            IEnumerable<string> files = Array.Empty<string>();
            IEnumerable<string> directories = Array.Empty<string>();

            try
            {
                files = Directory.EnumerateFiles(current, fileName, SearchOption.TopDirectoryOnly).ToArray();
                directories = Directory.EnumerateDirectories(current, "*", SearchOption.TopDirectoryOnly).ToArray();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            foreach (var file in files)
                yield return file;

            foreach (var directory in directories)
                pending.Push(directory);
        }
    }

    private static string? ReadPath(JsonElement paths, string name)
    {
        return paths.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static bool IsVodkaExecutable(string? path)
    {
        return !string.IsNullOrWhiteSpace(path)
            && string.Equals(Path.GetFileName(path), RuntimeName, StringComparison.OrdinalIgnoreCase)
            && File.Exists(path);
    }

    private static string ValidDirectoryOrFallback(string? configured, string fallback)
    {
        return !string.IsNullOrWhiteSpace(configured) && Path.IsPathFullyQualified(configured)
            ? configured
            : fallback;
    }
}
