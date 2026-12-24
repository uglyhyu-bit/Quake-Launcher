namespace Quake.Launcher;

internal sealed record LaunchResult(bool Success, string Message, int? ProcessId = null, string? LogFile = null)
{
    public static LaunchResult Started(int processId, string logFile) =>
        new(true, "Compatibility backend process started. This does not yet confirm that GTA 6 loaded.", processId, logFile);
    public static LaunchResult Failed(string message) => new(false, message);
}
