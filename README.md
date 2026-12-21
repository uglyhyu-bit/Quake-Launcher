# Quake Launcher

A Windows launcher focused on measurable GTA VI performance improvements.

## Project goals

- Hybrid launcher architecture: native Windows integration with a lightweight desktop UI.
- Select and remember the game installation folder.
- Use Smart Discovery to inventory likely launch components and supporting metadata.
- Keep discovery separate from execution: unknown files are never started automatically.
- Launch GTA VI through a validated VODKA runtime installation in compatibility mode.
- Never claim an FPS gain without repeatable measurements.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows x64

## Current milestone: 0.5.0 — VODKA Runtime Bridge

Implemented:
- Finds VODKA under the current Windows user's LocalAppData\VODKA directory.
- Reads the VODKA launcher configuration to locate its runtime and support directories.
- Validates the runtime executable, selected game executable and shader-replace directory.
- Starts the runtime using VODKA's Windows play command shape: `vodka.exe run <game_scarlett_master.exe> --execute`.
- Prepares the core LARP environment paths for the selected game, data, cache and shader replacement directories.
- Keeps Smart Discovery separate from runtime execution.

Important limitations:
- This is a compatibility bridge and still depends on an installed VODKA runtime. It is not an independent Quake runtime.
- The bridge currently prepares the core paths only; it does not yet expose or reproduce all VODKA graphics settings, runtime installation, shader preparation or hardware-specific behavior.
- A successful runtime process start does not prove that GTA VI loaded successfully.
- No FPS improvement is claimed until repeatable in-game measurements show one.

## Build

Open `src/Quake.Launcher/Quake.Launcher.csproj` in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet publish src/Quake.Launcher/Quake.Launcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish
```
