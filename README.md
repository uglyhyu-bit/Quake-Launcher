# Quake Launcher

A Windows launcher focused on measurable GTA VI performance improvements.

## Project goals

- Hybrid launcher architecture: native Windows integration with a lightweight desktop UI.
- Select the game installation folder and locate a candidate executable inside it.
- Detect the game and inspect hardware before applying changes.
- Keep monitoring, game configuration, optimization, and UI as separate modules.
- Never claim an FPS gain without repeatable measurements.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows x64

## Current milestone: 0.2.1

The launcher can select a game installation folder, search it and its subfolders for a GTA-named executable, and remember the discovered executable path. This is still a basic Windows process-start implementation; it does not yet reproduce VODKA's launch method or integrate with a game platform launcher.

## Build

Open `src/Quake.Launcher/Quake.Launcher.csproj` in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet build src/Quake.Launcher/Quake.Launcher.csproj -c Release
```

## Safety

All future optimization actions must be explicit, reversible where possible, and logged. No undocumented registry tweaks or process termination.
