using System.Diagnostics;

namespace Quake.Launcher;

/// <summary>Stable boundary between Quake's launcher/runtime host and a compatibility implementation.</summary>
internal interface IRuntimeBackend
{
    string Id { get; }
    RuntimeBackendConfiguration Resolve(string gameExecutable, string installationFolder);
    ProcessStartInfo CreateStartInfo(string gameExecutable, RuntimeBackendConfiguration configuration);
}

internal sealed record RuntimeBackendConfiguration(
    string ExecutablePath,
    string RootDirectory,
    string GameDirectory,
    string DataDirectory,
    string CacheDirectory,
    string ShaderReplaceDirectory);
