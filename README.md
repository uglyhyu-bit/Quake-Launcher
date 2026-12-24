# Quake Launcher

A Windows launcher focused on measurable GTA VI performance improvements.

## Project goals

- Hybrid launcher architecture: native Windows integration with a lightweight desktop UI.
- Select and remember the game installation folder.
- Discover the game executable in nested folders without requiring manual EXE selection.
- Keep discovery separate from execution: unknown files are never started automatically.
- Build an independent Quake runtime over time, with compatibility backends validated independently.
- Never claim an FPS gain without repeatable measurements.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows x64

## Current milestone: 0.7.2 — Live Hardware Telemetry

Implemented:
- Accepts the common layout where the selected installation root contains a Game subfolder.
- Verifies that the discovered executable remains inside the selected installation root.
- Keeps launcher-facing launch control separate from Quake's runtime orchestration.
- Defines the Quake-owned IRuntimeBackend contract for backend identity, configuration resolution, and process preparation.
- Moves VODKA-specific discovery, command-line arguments, working directory, and LARP_* environment setup into VodkaRuntimeBackend.
- Makes runtime preflight checks backend-neutral.
- Writes timestamped diagnostic logs under %LOCALAPPDATA%\\QuakeLauncher\\Logs.
- Captures backend standard output and error into the same log.
- Monitors the backend process until exit and records its exit code.
- Serializes concurrent log writes so stdout and stderr callbacks do not interleave writes.
- Displays total CPU load and system RAM usage using Windows system APIs.
- Reads NVIDIA GPU utilization and whole-adapter dedicated VRAM usage through `nvidia-smi`, refreshed every two seconds.
- Clearly labels VRAM as whole-adapter usage; it is not presented as GTA VI process-only memory.
- Updates the UI labels to reflect the Quake Runtime Host instead of the older 0.5.0 bridge.

Current limitations:
- VODKA remains the only implemented backend. The interface is an architectural seam, not a replacement compatibility runtime.
- A successful process start does not prove that GTA VI initialized successfully; the exit code and captured backend output are diagnostic evidence, not a game-ready signal.
- Preflight checks validate known files and folders; they do not prove every DLL, driver, API, or game asset is compatible.
- Hardware telemetry is observational only; it does not free VRAM, cap allocation, or change game graphics settings.
- NVIDIA telemetry requires `nvidia-smi` to be available in PATH. If unavailable, the UI reports that state rather than inventing values.
- No FPS improvement is claimed until repeatable in-game measurements show one.

## Independent Quake Runtime roadmap

1. Runtime contract and diagnostics — implemented initial contract and preflight logging.
2. Backend isolation — implemented IRuntimeBackend and the VODKA adapter.
3. Independent compatibility core — research and implement the required Xbox/Scarlett-facing APIs and graphics translation layers.
4. Shader and graphics pipeline — build and validate shader handling, pipeline cache, and supported upscaling integrations.
5. Conformance testing — compare startup, correctness, stability, and measured frame-time results against a known baseline.

VODKA is GPL-3.0 licensed. Any code copied or adapted from it must retain the required notices and comply with the GPL-3.0 terms. Quake's new backend contract and adapter are written as Quake-owned code; this does not imply that the compatibility implementation already exists.

## Build

Open src/Quake.Launcher/Quake.Launcher.csproj in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet publish src/Quake.Launcher/Quake.Launcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish
```
