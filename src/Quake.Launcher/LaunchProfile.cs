using System.IO;

namespace Quake.Launcher;

/// <summary>
/// Describes a normal, user-authorized game launch.
/// This profile does not modify game files or bypass platform checks.
/// </summary>
internal sealed record LaunchProfile(
    string ExecutablePath,
    string? Arguments = null,
    string? WorkingDirectory = null)
{
    public string ResolvedWorkingDirectory =>
        string.IsNullOrWhiteSpace(WorkingDirectory)
            ? Path.GetDirectoryName(Path.GetFullPath(ExecutablePath))!
            : WorkingDirectory;
}
