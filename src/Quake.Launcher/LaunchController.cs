namespace Quake.Launcher;

internal sealed class LaunchController
{
    private readonly RuntimeHost _runtimeHost = new();
    public LaunchResult Launch(string executablePath, string installationFolder) =>
        _runtimeHost.StartCompatibilityBackend(executablePath, installationFolder);
}
