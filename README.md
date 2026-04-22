# MultiSave Checkpoint

A small SMAPI companion mod for **Multi Save - Continued**.

Version: 0.2.1

## What it does

- Press the configured hotkey to open Stardew Valley's normal save screen.
- After that save finishes, the mod asks **Multi Save - Continued** to create a backup save point.
- It does **not** add any quickload feature.
- Normal overnight saves still work normally.

## Default hotkey

- `F6`

## Requirements

- SMAPI
- Multi Save - Continued
- Generic Mod Config Menu (optional, for in-game settings)

## Build

This is a ready-to-build source project.

1. Install the .NET SDK used by current SMAPI mods.
2. Open a terminal in this folder.
3. Run:

```bash
dotnet build -c Release -p:EnableModDeploy=false
```

The built mod folder will be under:

```text
bin/Release/net6.0/
```

Copy the built `MultiSaveCheckpoint` output into your Stardew Valley `Mods` folder.

## Notes

- This relies on Multi Save - Continued's internal backup method, so it should be kept up to date with that mod.
- If a future Stardew update changes the internal save menu type, the mod may need a small code update.
- Midday saving is never as universally safe as the game's normal end-of-day save flow.
