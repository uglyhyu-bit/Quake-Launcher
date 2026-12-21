using System.Diagnostics;
using System.IO;

namespace Quake.Launcher;

/// <summary>Quake-owned orchestration layer. Concrete compatibility details live in backend adapters.</summary>
internal sealed class RuntimeHost
{
    private readonly IRuntimeBackend _backend;

    public RuntimeHost() : this(new VodkaRuntimeBackend()) { }

    internal RuntimeHost(IRuntimeBackend backend)
    {
        _backend = backend ?? throw new ArgumentNullException(nameof(backend));
    }

    public LaunchResult StartCompatibilityBackend(string gameExecutable, string installationFolder)
    {
        var logFile = string.Empty;
        try
        {
            var gameExe = Path.GetFullPath(gameExecutable);
            var configuration = _backend.Resolve(gameExe, installationFolder);
            var preflight = RuntimeDiagnostics.Check(gameExe, configuration);
            logFile = preflight.LogFile;
            RuntimeDiagnostics.Append(logFile, $"Selected backend: {_backend.Id}.");

            if (!preflight.CanLaunch)
            {
                var errors = string.Join(" ", preflight.Errors.Select(item => item.Message));
                RuntimeDiagnostics.Append(logFile, "Launch blocked by preflight validation.");
                return LaunchResult.Failed($"Runtime check failed: {errors} Log: {logFile}");
            }

            var startInfo = _backend.CreateStartInfo(gameExe, configuration);
            RuntimeDiagnostics.Append(logFile, $"Starting backend '{_backend.Id}'.");
            var process = Process.Start(startInfo);
            if (process is null)
            {
                RuntimeDiagnostics.Append(logFile, "Process.Start returned null.");
                return LaunchResult.Failed($"Windows did not return a runtime process handle. Log: {logFile}");
            }

            RuntimeDiagnostics.Append(logFile, $"Backend process started. PID={process.Id}.");
            return LaunchResult.Started(process, logFile);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                   or ArgumentException or InvalidOperationException
                                   or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            if (!string.IsNullOrWhiteSpace(logFile))
                RuntimeDiagnostics.Append(logFile, $"EXCEPTION: {ex}");
            return LaunchResult.Failed($"Quake Runtime could not prepare backend '{_backend.Id}': {ex.Message}" +
                (string.IsNullOrWhiteSpace(logFile) ? string.Empty : $" Log: {logFile}"));
        }
    }
}
