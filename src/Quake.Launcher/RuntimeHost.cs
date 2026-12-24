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
            startInfo.UseShellExecute = false;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            RuntimeDiagnostics.Append(logFile, $"Starting backend '{_backend.Id}'.");
            var process = Process.Start(startInfo);
            if (process is null)
            {
                RuntimeDiagnostics.Append(logFile, "Process.Start returned null.");
                return LaunchResult.Failed($"Windows did not return a runtime process handle. Log: {logFile}");
            }

            var processId = process.Id;
            RuntimeDiagnostics.Append(logFile, $"Backend process started. PID={processId}.");
            _ = ObserveProcessAsync(process, logFile);
            return LaunchResult.Started(processId, logFile);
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

    private static async Task ObserveProcessAsync(Process process, string logFile)
    {
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
                RuntimeDiagnostics.Append(logFile, $"[backend:stdout] {e.Data}");
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
                RuntimeDiagnostics.Append(logFile, $"[backend:stderr] {e.Data}");
        };

        try
        {
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync().ConfigureAwait(false);
            RuntimeDiagnostics.Append(logFile, $"Backend process exited. ExitCode={process.ExitCode}.");
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException
                                   or System.ComponentModel.Win32Exception)
        {
            RuntimeDiagnostics.Append(logFile, $"Process monitoring error: {ex.Message}");
        }
        finally
        {
            process.Dispose();
        }
    }
}
