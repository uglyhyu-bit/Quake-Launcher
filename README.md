# Quake Launcher

A Windows launcher focused on measurable GTA VI performance improvements.

## Project goals

- Hybrid launcher architecture: native Windows integration with a lightweight desktop UI.
- Select and remember the game installation folder.
- Use Smart Discovery to inventory likely launch components and supporting metadata.
- Keep discovery separate from execution: unknown files are never started automatically.
- Launch GTA VI through a validated VODKA runtime installation in compatibility mode.
- Measure CPU, system RAM, GPU utilization and dedicated NVIDIA VRAM before making optimization claims.
- Never claim an FPS gain without repeatable in-game measurements.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows x64

## Current milestone: 0.6.0 — Hardware Telemetry

Implemented:
- Live CPU utilization using Windows system-time counters.
- Live system RAM usage using GlobalMemoryStatusEx.
- NVIDIA GPU name, utilization and dedicated VRAM usage/total through the NVIDIA driver's `nvidia-smi` utility.
- Two-second refresh interval; telemetry is read-only and runs off the UI thread.
- Clear unavailable-state messaging when NVIDIA telemetry cannot be queried.

Important limitations:
- This is still a VODKA compatibility bridge, not an independent Quake runtime.
- Telemetry does not change GTA VI settings, clocks, power limits or driver state.
- A VRAM budget is not a hard VRAM cap. Actual resource allocation remains controlled by the game, runtime and graphics driver.
- This milestone does not promise an FPS increase. First collect repeatable baseline measurements, then implement only controls supported by the runtime and verify them in-game.
- NVIDIA VRAM telemetry requires a working NVIDIA driver installation with `nvidia-smi` available.

## Build

Open `src/Quake.Launcher/Quake.Launcher.csproj` in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet publish src/Quake.Launcher/Quake.Launcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish
```
