# MultiSave Checkpoint patch bundle

This bundle updates the code with:
- a `SaveState` enum instead of two booleans
- timeout-based recovery reset
- extra safety checks for minigames, dialogue, and fade transitions
- i18n-based user-facing strings
- cleaner hook resolution and backup invocation
- basic startup diagnostics

## Files included
- `ModEntry.cs`
- `ModConfig.cs`
- `IGenericModConfigMenuApi.cs`
- `MultiSaveCheckpoint.csproj`
- `i18n/default.json`

## How to apply
Replace the matching files in your source project with the files in this bundle, then rebuild.

Recommended build command:
`dotnet build -c Release -p:EnableModDeploy=false`
