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

## Current milestone: 0.5.1 — Runtime Bridge Path Fix

Implemented:
- Accepts the common layout where the selected installation root contains a `Game` subfolder.
- Verifies that the discovered executable remains inside the selected installation root.
- Passes the executable's containing directory as `LARP_GAME_DIR`, matching the runtime's expected directory semantics.
- Keeps the selected installation root separate from the actual game directory.
- Starts the configured compatibility runtime with the validated game executable.

Current limitation:
- The compatibility backend is still the installed VODKA runtime. Quake does not yet contain an independent Xbox compatibility/runtime implementation.
- A process-start success does not prove that the game initialized successfully.
- No FPS improvement is claimed until repeatable in-game measurements show one.

## Independent Quake Runtime roadmap

The long-term goal is to replace the external backend with Quake-owned components. This is a separate engineering project, not a rename of the current bridge:

1. Runtime contract and diagnostics: structured configuration, validation, logs, exit codes and crash reports.
2. Runtime host: controlled process lifecycle, environment construction, cache/data directories and dependency checks.
3. Compatibility implementation: research and implement the required Xbox/Scarlett-facing APIs and graphics translation layers.
4. Shader and graphics pipeline: build and validate shader handling, pipeline cache and supported upscaling integrations.
5. Conformance testing: compare startup, correctness, stability and measured frame-time results against a known baseline.

VODKA is GPL-3.0 licensed. Any code copied or adapted from it must retain the required notices and comply with the GPL-3.0 terms. A clean-room implementation can use documented behavior and independently written code, but it still needs substantial compatibility engineering.

## Build

Open `src/Quake.Launcher/Quake.Launcher.csproj` in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet publish src/Quake.Launcher/Quake.Launcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish
```
