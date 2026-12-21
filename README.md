# Quake Launcher

A Windows launcher focused on measurable GTA VI performance improvements.

## Project goals

- Hybrid launcher architecture: native Windows integration with a lightweight desktop UI.
- Detect the game and inspect hardware before applying changes.
- Keep monitoring, game configuration, optimization, and UI as separate modules.
- Never claim an FPS gain without repeatable measurements.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows x64

## Version 0.1.0 scope

This first milestone establishes the application shell and a clean module structure. It does not yet modify system settings or claim to optimize the game.

## Build

Open `src/Quake.Launcher/Quake.Launcher.csproj` in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet build src/Quake.Launcher/Quake.Launcher.csproj -c Release
```

## Safety

All future optimization actions must be explicit, reversible where possible, and logged. No undocumented registry tweaks or process termination.
