# MultiSave Checkpoint save-failure patch bundle

This patch adds graceful handling for failed mid-day saves.

## What changed
- detects when the vanilla save menu closes without the `Saved` event firing
- resets the internal checkpoint state cleanly after a failed save
- shows a player-facing error explaining that another mod may not support mid-day saving
- preserves the existing timeout recovery and safety checks

## Files included
- `ModEntry.cs`
- `i18n/default.json`

## How to apply
Replace the matching files in your source project with the files in this bundle, then rebuild.

Recommended build command:
`dotnet build -c Release -p:EnableModDeploy=false`
