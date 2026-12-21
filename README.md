# Quake Launcher

A Windows launcher focused on measurable GTA VI performance improvements.

## Project goals

- Hybrid launcher architecture: native Windows integration with a lightweight desktop UI.
- Select and remember the game installation folder without searching for an executable.
- Detect the game and inspect hardware before applying changes.
- Keep monitoring, game configuration, optimization, and UI as separate modules.
- Never claim an FPS gain without repeatable measurements.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows x64

## Current milestone: 0.2.2

The launcher lets the user select the GTA VI installation folder and saves that folder path in the local application settings. It does not scan the folder for an executable, and the launch button remains disabled until a proper launch mechanism is implemented.

## Build

Open `src/Quake.Launcher/Quake.Launcher.csproj` in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet build src/Quake.Launcher/Quake.Launcher.csproj -c Release
```

## Safety

All future optimization actions must be explicit, reversible where possible, and logged. No undocumented registry tweaks or process termination.
