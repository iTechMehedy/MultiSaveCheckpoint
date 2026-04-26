# Multi Save Checkpoint - Standard Edition

**Multi Save Checkpoint - Standard Edition** is a companion mod for **Multi Save - Continued**. It creates safer daytime checkpoint saves through Stardew Valley's normal save flow, then asks Multi Save - Continued to create a backup checkpoint.

This is the **Standard Edition**. It uses Stardew Valley's normal save flow. For live QuickSave-based checkpoints, use **Multi Save Checkpoint - QuickSave Edition** instead.

Do not install both editions at the same time unless you intentionally disable one and use separate hotkeys.

---

## What it does

Manual checkpoint flow:

1. Press the checkpoint hotkey.
2. The mod opens Stardew Valley's normal save flow.
3. The mod waits for the save to complete.
4. The mod waits for the tracked save menu to close.
5. The mod calls **Multi Save - Continued** to create a backup checkpoint.

Automatic checkpoint flow:

1. Enable automatic backups in config or Generic Mod Config Menu.
2. Choose an interval from 2 to 15 minutes.
3. The mod waits until the interval is reached.
4. If the game is in a safe state, it starts the same standard checkpoint flow.
5. If the game is not safe, it waits and retries later.

Later, you can restore the created checkpoint through **Multi Save - Continued**.

---

## Important behavior

This is **not** a traditional quicksave / quickload mod.

Multi Save Checkpoint - Standard Edition does **not** restore:

- your exact tile
- your exact second
- your animation frame
- your open menu
- your temporary event state
- your exact in-world position

Instead, it uses Stardew Valley's normal save system.

When you load a checkpoint later:

- you start at **6:00 AM**
- you wake up from bed like a normal save
- your saved progress is still kept

This makes the mod behave more like a **safe progress checkpoint system** than a true save-anywhere system.

---

## Features

- Create a daytime checkpoint save with one hotkey.
- Optional automatic checkpoint backups.
- Automatic backup interval from 2 to 15 minutes.
- Uses Stardew Valley's normal save process.
- Creates a Multi Save - Continued backup after saving.
- Keeps normal overnight saves unchanged.
- Configurable checkpoint hotkey.
- Optional HUD messages.
- Generic Mod Config Menu support.
- Master enable / disable option.
- Advanced timing options for troubleshooting.
- Compatibility guards for known problematic mod states.
- Detailed SMAPI log messages with clear error codes.

---

## Automatic backups

Automatic backups are disabled by default.

Default automatic backup settings:

```text
Enabled: false
Interval: 5 minutes
Range: 2 to 15 minutes
Step: 1 minute
```

Recommended intervals:

```text
2 minutes  = frequent testing / very frequent checkpointing
5 minutes  = balanced default
7-10 minutes = heavy modded saves if saving feels too frequent
15 minutes = about once per Stardew Valley day
```

Automatic backups use the same safety checks as manual checkpoints. They only run while a save is loaded, and they will not start during menus, dialogue, minigames, events, screen transitions, unsafe runtime states, incompatible mods, missing dependencies, or while another checkpoint is already running.

If an automatic backup is due but blocked, the mod retries later instead of showing repeated HUD warning messages.

---

## Requirements

Required:

- [SMAPI](https://smapi.io/)
- Multi Save - Continued

Optional:

- Generic Mod Config Menu

Generic Mod Config Menu is only needed if you want to edit settings in-game.

---

## Default hotkey

The default checkpoint key is:

```text
F6
```

You can change it through:

- Generic Mod Config Menu
- `config.json`

---

## Configuration

Default config:

```json
{
  "EnableMod": true,
  "SaveKey": "F6",
  "ShowHudMessages": true,
  "EnableAutomaticBackups": false,
  "AutomaticBackupIntervalMinutes": 5,
  "BlockKnownIncompatibleMods": true,
  "BlockKnownIncompatibleRuntimeObjects": true,
  "ButtonCooldownMilliseconds": 1500,
  "SaveTimeoutSeconds": 20,
  "SaveCompletionGraceMilliseconds": 900
}
```

### Config options

| Option                                 | Description                                                              |
| -------------------------------------- | ------------------------------------------------------------------------ |
| `EnableMod`                            | Enables or disables the mod.                                             |
| `SaveKey`                              | Hotkey used to create a checkpoint.                                      |
| `ShowHudMessages`                      | Shows short in-game messages when saving succeeds or fails.              |
| `EnableAutomaticBackups`               | Enables automatic standard checkpoint backups.                           |
| `AutomaticBackupIntervalMinutes`       | Minutes between automatic backup attempts. Range: 2 to 15.               |
| `BlockKnownIncompatibleMods`           | Blocks checkpoint saving when known incompatible mods are detected.      |
| `BlockKnownIncompatibleRuntimeObjects` | Blocks checkpoint saving when known unsafe runtime objects are detected. |
| `ButtonCooldownMilliseconds`           | Cooldown after pressing the checkpoint hotkey.                           |
| `SaveTimeoutSeconds`                   | Maximum time to wait for the save flow to complete.                      |
| `SaveCompletionGraceMilliseconds`      | Grace period used after the tracked save menu closes.                    |

Timing values are clamped internally so invalid values should not easily break the checkpoint workflow.

---

## How the checkpoint flow works

### Save flow

1. Player presses the checkpoint hotkey, or the automatic interval becomes due.
2. The mod checks that saving is currently safe.
3. The mod opens Stardew Valley's normal `SaveGameMenu`.
4. The game performs a normal save.
5. SMAPI fires the `Saved` event.
6. The tracked save menu closes.
7. The mod calls Multi Save - Continued's backup hook.
8. Multi Save - Continued creates a checkpoint backup.
9. The automatic backup timer is reset.
10. The mod returns to idle state.

### Safety checks

Before starting a checkpoint, the mod checks for unsafe states such as:

- player not in world
- menu already open
- dialogue active
- event active
- minigame active
- screen fade active
- incompatible mod state
- missing Multi Save backup hook
- another checkpoint already running

---

## SMAPI log codes

Multi Save Checkpoint - Standard Edition uses log codes to make troubleshooting easier.

| Code prefix   | Meaning                                     |
| ------------- | ------------------------------------------- |
| `MSC-INIT-*`  | Startup and dependency detection            |
| `MSC-PRE-*`   | Preflight checks before saving              |
| `MSC-SAVE-*`  | Vanilla save menu and save session tracking |
| `MSC-MS-*`    | Multi Save backup hook                      |
| `MSC-AUTO-*`  | Automatic backup scheduling                 |
| `MSC-STATE-*` | Internal workflow state changes             |

---

## Building from source

Build Release mode with:

```bash
dotnet build -c Release -p:EnableModDeploy=false
```

This assumes `StardewValley.targets` is already available in your user directory or build environment.
