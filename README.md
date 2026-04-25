# Multi Save Checkpoint - Standard Edition

**Multi Save Checkpoint - Standard Edition** is a small companion mod for **Multi Save - Continued**.  
It lets you create a safer daytime checkpoint save with one hotkey.

This is the **Standard Edition**. It uses Stardew Valley’s normal save flow. For live QuickSave-based checkpoints, use **Multi Save Checkpoint - QuickSave Edition** instead.

Do not install both editions at the same time unless you intentionally disable one and use separate hotkeys.

This mod is designed for players who want a practical way to protect progress during the day without using a full save-anywhere quickload system.

---

## What it does

When you press the checkpoint hotkey, the mod:

1. Opens Stardew Valley’s normal save flow.
2. Waits for the game save to complete.
3. Waits for the tracked save menu to close.
4. Calls **Multi Save - Continued** to create a backup checkpoint.

Later, you can restore that checkpoint through **Multi Save - Continued**.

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

Instead, it uses Stardew Valley’s normal save system.

When you load a checkpoint later:

- you start at **6:00 AM**
- you wake up from bed like a normal save
- your saved progress is still kept

This makes the mod behave more like a **safe progress checkpoint system** than a true save-anywhere system.

---

## Why this approach?

Many quicksave-style mods try to capture and restore the exact game moment.  
That can be more invasive and may conflict with:

- game state
- map state
- events
- NPC schedules
- menus
- animations
- other mods

Multi Save Checkpoint - Standard Edition takes a simpler and safer approach:

1. use Stardew Valley’s own save flow
2. wait for the save to finish
3. create a Multi Save backup from that saved state

This keeps the mod focused, predictable, and easier to maintain.

---

## Features

- Create a daytime checkpoint save with one hotkey.
- Uses Stardew Valley’s normal save process.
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

## Good use cases

Multi Save Checkpoint - Standard Edition is useful when you want to save progress before:

- mining
- fishing
- testing modded content
- risky gameplay moments
- long play sessions
- unstable modded setups
- possible crashes or power loss

---

## What it does not do

Multi Save Checkpoint - Standard Edition does **not**:

- quickload
- restore your exact tile or time
- restore your exact animation or menu state
- replace Stardew Valley’s overnight save behavior
- act as a full save-anywhere system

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
| `BlockKnownIncompatibleMods`           | Blocks checkpoint saving when known incompatible mods are detected.      |
| `BlockKnownIncompatibleRuntimeObjects` | Blocks checkpoint saving when known unsafe runtime objects are detected. |
| `ButtonCooldownMilliseconds`           | Cooldown after pressing the checkpoint hotkey.                           |
| `SaveTimeoutSeconds`                   | Maximum time to wait for the save flow to complete.                      |
| `SaveCompletionGraceMilliseconds`      | Grace period used after the tracked save menu closes.                    |

Timing values are clamped internally so invalid values should not easily break the checkpoint workflow.

---

## How the checkpoint flow works

### Save flow

1. Player presses the checkpoint hotkey.
2. The mod checks that saving is currently safe.
3. The mod opens Stardew Valley’s normal `SaveGameMenu`.
4. The game performs a normal save.
5. SMAPI fires the `Saved` event.
6. The tracked save menu closes.
7. The mod calls Multi Save - Continued’s backup hook.
8. Multi Save - Continued creates a checkpoint backup.
9. The mod returns to idle state.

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
| `MSC-STATE-*` | Internal workflow state changes             |

### Common codes

| Code            | Meaning                              |
| --------------- | ------------------------------------ |
| `MSC-PRE-000`   | Preflight passed.                    |
| `MSC-SAVE-001`  | Checkpoint started.                  |
| `MSC-SAVE-007`  | SMAPI `Saved` event received.        |
| `MSC-SAVE-008`  | Tracked save menu closed.            |
| `MSC-SAVE-009`  | Save session completed successfully. |
| `MSC-MS-001`    | Multi Save backup started.           |
| `MSC-MS-002`    | Multi Save backup completed.         |
| `MSC-STATE-001` | Workflow state changed.              |

---

## Troubleshooting

### The checkpoint key does nothing

Check that:

- the mod is enabled
- you are loaded into a save
- no menu or dialogue is open
- you are not in an event or minigame
- the hotkey is not conflicting with another mod

Also check the SMAPI console for `MSC-PRE-*` messages.

---

### Multi Save backup is not created

Check that:

- Multi Save - Continued is installed
- Multi Save - Continued loaded successfully
- the Multi Save backup hook was resolved at startup

Look for:

```text
MSC-INIT-004
MSC-INIT-005
MSC-MS-001
MSC-MS-002
```

---

### Save starts but checkpoint fails

Check the SMAPI log for:

```text
MSC-SAVE-*
MSC-MS-*
```

These messages show whether the failure happened during:

- save menu creation
- vanilla save completion
- save menu closing
- Multi Save backup creation

---

### The game loads at 6:00 AM instead of the exact time I saved

That is expected.

This mod uses Stardew Valley’s normal save system.
It keeps your saved progress, but loading behaves like a normal save and starts at **6:00 AM**.

---

## Building from source

Build Release mode with:

```bash
dotnet build -c Release -p:EnableModDeploy=false
```

This assumes `StardewValley.targets` is already available in your user directory or build environment.

---

## Source layout

| File / Folder                         | Purpose                                             |
| ------------------------------------- | --------------------------------------------------- |
| `ModEntry.cs`                         | Main mod entry point                                |
| `ModConfig.cs`                        | Config model                                        |
| `Infrastructure/ModConstants.cs`      | IDs, constants, timing limits                       |
| `Models/`                             | Small workflow models                               |
| `Services/CheckpointWorkflow.cs`      | Main checkpoint workflow                            |
| `Services/CheckpointStartGuard.cs`    | Preflight safety checks                             |
| `Services/SaveMenuLauncher.cs`        | Vanilla save menu reflection                        |
| `Services/MultiSaveIntegration.cs`    | Multi Save hook resolution                          |
| `Services/GmcmRegistrar.cs`           | GMCM config UI                                      |
| `Services/PlayerNotifier.cs`          | HUD messages                                        |
| `Infrastructure/DiagnosticContext.cs` | Save folder and diagnostic helpers                  |
| `Services/SaveSessionTracker.cs`      | Tracks the active vanilla save menu and Saved event |
| `i18n/default.json`                   | User-facing text                                    |

---

## Compatibility notes

Multi Save Checkpoint is designed to be conservative.

It does not attempt to serialize or restore temporary game state itself.
Instead, it relies on Stardew Valley’s normal save flow and Multi Save - Continued’s backup system.

This makes it safer than many true save-anywhere systems, but also means it does not restore the exact moment where the hotkey was pressed.

---

## Recommended for players who want

- a simple daytime checkpoint button
- safer progress protection
- Multi Save - Continued integration
- normal Stardew Valley load behavior
- better protection against crashes or power loss

---

## Not recommended if you want

- true quickload
- exact-position restore
- exact-time restore
- save-anywhere behavior
- restoring temporary event or menu state

---

## Credits

Created as a companion mod for **Multi Save - Continued**.

Built for players who want a practical and safer way to checkpoint progress during the day without turning Stardew Valley into a full save-anywhere game.
