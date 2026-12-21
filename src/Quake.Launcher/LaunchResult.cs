using System.Diagnostics;

namespace Quake.Launcher;

internal sealed record LaunchResult(bool Success, string Message, int? ProcessId = null)
{
    public static LaunchResult Started(Process process) =>
        new(true, "VODKA runtime launch request started.", process.Id);

    public static LaunchResult Failed(string message) => new(false, message);
}
