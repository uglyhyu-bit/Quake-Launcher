# Quake Launcher

A Windows launcher focused on measurable GTA VI performance improvements.

## Project goals

- Hybrid launcher architecture: native Windows integration with a lightweight desktop UI.
- Select and remember the game installation folder.
- Inspect the installation and detect only explicitly recognized GTA VI executable names.
- Launch through the standard Windows process API without bypassing platform authentication or licensing.
- Keep monitoring, game configuration, optimization, and UI as separate modules.
- Never claim an FPS gain without repeatable measurements.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows x64

## Current milestone: 0.4.0

Implemented:
- Folder selection and persistence in the current Windows user profile.
- Installation structure analysis and EXE inventory.
- Conservative entry-point recognition: `GTA6.exe`, `GTAVI.exe`, and `GrandTheftAutoVI.exe`.
- Launch is enabled only when exactly one recognized executable is found.
- Standard Windows process launch with the executable's directory as its working directory.
- User-visible status and error reporting.

Limitations:
- This build does not reproduce VODKA's undocumented launch behavior.
- It does not infer third-party loaders, custom command-line arguments, or platform-specific hand-off procedures.
- If no recognized executable or multiple candidates are found, Quake deliberately refuses automatic launch.
- A successful Windows process-start request is not proof that the game fully loaded; this still requires a local test.

## Build

Open `src/Quake.Launcher/Quake.Launcher.csproj` in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet publish src/Quake.Launcher/Quake.Launcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish
```

## Safety and reliability

Quake starts only a recognized game executable using standard Windows process creation. It does not modify game files, bypass authentication/licensing, terminate unrelated processes, or apply undocumented system tweaks. All launch outcomes are reported in the UI.
