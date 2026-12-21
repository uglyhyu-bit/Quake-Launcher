# Quake Launcher

A Windows launcher focused on measurable GTA VI performance improvements.

## Project goals

- Hybrid launcher architecture: native Windows integration with a lightweight desktop UI.
- Select and remember the game installation folder.
- Discover the game executable in nested folders without requiring manual EXE selection.
- Keep discovery separate from execution: unknown files are never started automatically.
- Build an independent Quake runtime over time, with a compatibility backend that can be validated independently.
- Never claim an FPS gain without repeatable measurements.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows x64

## Current milestone: 0.6.0 — Runtime Host foundation

Implemented:
- Accepts the common layout where the selected installation root contains a `Game` subfolder.
- Verifies that the discovered executable remains inside the selected installation root.
- Separates launcher-facing launch control from runtime orchestration.
- Adds runtime preflight checks for executable files, runtime directories, shader replacement files, and writable data/cache directories.
- Writes a timestamped diagnostic log under `%LOCALAPPDATA%\\QuakeLauncher\\Logs`.
- Starts the current VODKA compatibility backend with a clean LARP environment and the expected run command.

Current limitations:
- The current backend is still VODKA. This milestone creates Quake-owned orchestration and diagnostics; it is not yet an independent Xbox/Scarlett compatibility implementation.
- A successful process start does not prove that GTA VI initialized successfully.
- The preflight checks only validate known files and folders. They do not prove every DLL, driver, API, or game asset is compatible.
- No FPS improvement is claimed until repeatable in-game measurements show one.

## Independent Quake Runtime roadmap

1. Runtime contract and diagnostics: structured configuration, validation, logs, exit codes and crash reports.
2. Runtime backend interface: isolate compatibility backends behind a stable Quake-owned contract.
3. Compatibility implementation: research and implement the required Xbox/Scarlett-facing APIs and graphics translation layers.
4. Shader and graphics pipeline: build and validate shader handling, pipeline cache and supported upscaling integrations.
5. Conformance testing: compare startup, correctness, stability and measured frame-time results against a known baseline.

VODKA is GPL-3.0 licensed. Any code copied or adapted from it must retain the required notices and comply with the GPL-3.0 terms. A clean-room implementation can use documented behavior and independently written code, but it still needs substantial compatibility engineering.

## Build

Open `src/Quake.Launcher/Quake.Launcher.csproj` in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet publish src/Quake.Launcher/Quake.Launcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish
```
