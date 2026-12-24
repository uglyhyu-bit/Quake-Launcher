# Quake Launcher

A Windows launcher focused on measurable GTA VI performance improvements.

## Project goals

- Hybrid launcher architecture: native Windows integration with a lightweight desktop UI.
- Select and remember the game installation folder.
- Discover the game executable in nested folders without requiring manual EXE selection.
- Keep discovery separate from execution: unknown files are never started automatically.
- Build an independent Quake runtime over time, with compatibility backends validated independently.
- Measure hardware usage before making optimization claims.
- Never claim an FPS gain without repeatable measurements.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows x64

## Current milestone: 0.7.2 — Live Hardware Telemetry

Implemented:
- Preserves the 0.7.1 Quake Runtime Host, backend separation and timestamped process diagnostics.
- Live CPU utilization using Windows system-time counters.
- Live system RAM usage using GlobalMemoryStatusEx.
- NVIDIA GPU name, utilization and dedicated VRAM usage/total through the NVIDIA driver's `nvidia-smi` utility.
- Two-second refresh interval; telemetry runs off the UI thread.
- Clear unavailable-state messaging when NVIDIA telemetry cannot be queried.

Current limitations:
- VODKA remains the only implemented compatibility backend. Quake does not yet contain an independent GTA VI runtime.
- Telemetry is read-only. It does not change GTA VI settings, clocks, power limits or driver state.
- A VRAM budget is not a hard VRAM cap. Actual resource allocation remains controlled by the game, runtime and graphics driver.
- This milestone does not promise an FPS increase. First collect repeatable baseline measurements, then implement only controls supported by the runtime and verify them in-game.
- NVIDIA VRAM telemetry requires a working NVIDIA driver installation with `nvidia-smi` available.
- A successful backend process start does not prove that GTA VI initialized successfully; use the runtime log and in-game measurements.

## Independent Quake Runtime roadmap

1. Runtime contract, preflight checks and process diagnostics — initial implementation.
2. Backend isolation — implemented `IRuntimeBackend` and VODKA adapter.
3. Hardware telemetry — read-only CPU, RAM, GPU and VRAM monitoring.
4. Independent compatibility core — research and implement required platform APIs and graphics translation layers.
5. Shader and graphics pipeline — build and validate shader handling, pipeline cache, and supported upscaling integrations.
6. Conformance testing — compare startup, correctness, stability, and measured frame-time results against a known baseline.

VODKA is GPL-3.0 licensed. Any code copied or adapted from it must retain the required notices and comply with the GPL-3.0 terms. Quake's backend contract and adapter are Quake-owned code; this does not imply that the compatibility implementation already exists.

## Build

Open `src/Quake.Launcher/Quake.Launcher.csproj` in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet publish src/Quake.Launcher/Quake.Launcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish
```
