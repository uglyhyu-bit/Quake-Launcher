# Quake Launcher

A Windows launcher focused on measurable GTA VI performance improvements.

## Project goals

- Hybrid launcher architecture: native Windows integration with a lightweight desktop UI.
- Select and remember the game installation folder.
- Use Smart Discovery to inventory likely launch components and supporting metadata.
- Keep discovery separate from execution: unknown files are never started automatically.
- Launch a uniquely recognized GTA VI executable through the standard Windows process API.
- Never claim an FPS gain without repeatable measurements.

## Technology

- C# / .NET 8
- WPF desktop UI
- Windows x64

## Current milestone: 0.4.1 — Quake Smart Discovery

Implemented:
- Folder selection and persistence in the current Windows user profile.
- Recursive inventory of EXE files, BAT/CMD scripts, LNK/URL shortcuts and common configuration/manifest files.
- Candidate ranking based on filenames and relative folder names (GTA, game, launcher, start, play, client and bootstrap terms).
- Candidate list with file type, heuristic score and relative path.
- Summary counts for inspected folders, executables, scripts, shortcuts and metadata.
- Direct launch remains enabled only when exactly one explicitly recognized GTA VI executable is found.

Safety and current limitations:
- Candidate scores are heuristic hints, not proof that a file is the correct entry point.
- Scripts, shortcuts, unknown executables and metadata are inventoried only; Quake does not execute them or follow their targets automatically.
- Configuration and manifest files are counted but are not yet parsed to reconstruct custom launcher hand-off behavior.
- This build does not reproduce VODKA's undocumented launch behavior.
- It does not bypass platform authentication/licensing or modify game files.
- A successful process-start request is not proof that the game fully loaded; local testing is required.

## Build

Open `src/Quake.Launcher/Quake.Launcher.csproj` in Visual Studio 2022 with the .NET desktop development workload, or run:

```powershell
dotnet publish src/Quake.Launcher/Quake.Launcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish
```

