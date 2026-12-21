using System.IO;
using System.Text;

namespace Quake.Launcher;

internal sealed record RuntimeDiagnostic(string Code, string Message, bool IsError);

internal sealed record RuntimePreflightReport(IReadOnlyList<RuntimeDiagnostic> Diagnostics, string LogFile)
{
    public bool CanLaunch => Diagnostics.All(item => !item.IsError);
    public IEnumerable<RuntimeDiagnostic> Errors => Diagnostics.Where(item => item.IsError);
}

internal static class RuntimeDiagnostics
{
    public static RuntimePreflightReport Check(string gameExecutable, VodkaRuntime runtime)
    {
        var items = new List<RuntimeDiagnostic>();
        var logDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuakeLauncher", "Logs");
        Directory.CreateDirectory(logDirectory);
        var logFile = Path.Combine(logDirectory, $"runtime-{DateTime.Now:yyyyMMdd-HHmmss}.log");

        CheckFile(runtime.ExecutablePath, "RUNTIME_EXE", "Compatibility runtime executable", items);
        CheckFile(gameExecutable, "GAME_EXE", "GTA 6 executable", items);
        CheckDirectory(runtime.RootDirectory, "RUNTIME_ROOT", "Runtime directory", items);
        CheckDirectory(runtime.ShaderReplaceDirectory, "SHADER_REPLACE", "Shader replacement directory", items);
        CheckWritableDirectory(runtime.DataDirectory, "DATA_DIR", "Runtime data directory", items);
        CheckWritableDirectory(runtime.CacheDirectory, "CACHE_DIR", "Runtime cache directory", items);
        WriteLog(logFile, gameExecutable, runtime, items);
        return new RuntimePreflightReport(items, logFile);
    }

    public static void Append(string logFile, string message)
    {
        try { File.AppendAllText(logFile, $"[{DateTimeOffset.Now:O}] {message}{Environment.NewLine}", Encoding.UTF8); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static void CheckFile(string path, string code, string label, ICollection<RuntimeDiagnostic> items) =>
        items.Add(File.Exists(path)
            ? new RuntimeDiagnostic(code, $"{label}: found.", false)
            : new RuntimeDiagnostic(code, $"{label}: missing ({path}).", true));

    private static void CheckDirectory(string path, string code, string label, ICollection<RuntimeDiagnostic> items) =>
        items.Add(Directory.Exists(path)
            ? new RuntimeDiagnostic(code, $"{label}: found.", false)
            : new RuntimeDiagnostic(code, $"{label}: missing ({path}).", true));

    private static void CheckWritableDirectory(string path, string code, string label, ICollection<RuntimeDiagnostic> items)
    {
        try
        {
            Directory.CreateDirectory(path);
            var probe = Path.Combine(path, $".quake-write-test-{Guid.NewGuid():N}.tmp");
            using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
            File.Delete(probe);
            items.Add(new RuntimeDiagnostic(code, $"{label}: writable.", false));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            items.Add(new RuntimeDiagnostic(code, $"{label}: not writable ({ex.Message}).", true));
        }
    }

    private static void WriteLog(string path, string gameExecutable, VodkaRuntime runtime, IEnumerable<RuntimeDiagnostic> items)
    {
        var lines = new List<string>
        {
            "QUAKE RUNTIME PREFLIGHT",
            $"Timestamp: {DateTimeOffset.Now:O}",
            $"Game executable: {gameExecutable}",
            $"Backend executable: {runtime.ExecutablePath}",
            $"Backend root: {runtime.RootDirectory}",
            $"Game directory: {Path.GetDirectoryName(gameExecutable)}",
            $"Data directory: {runtime.DataDirectory}",
            $"Cache directory: {runtime.CacheDirectory}",
            $"Shader replacement: {runtime.ShaderReplaceDirectory}",
            "",
            "CHECKS:"
        };
        lines.AddRange(items.Select(item => $"{(item.IsError ? "ERROR" : "OK")} [{item.Code}] {item.Message}"));
        File.WriteAllLines(path, lines, Encoding.UTF8);
    }
}
