# MultiSave Checkpoint proper save-failure fix patch

This patch improves failed-save handling after the real-world serialization error shown in testing.

## Why this patch exists
The test log shows the vanilla save started, then failed because another mod introduced a non-serializable type:
`Unlockable_Bundles.Lib.ShopObject` fileciteturn2file0

The old failure detection could react too quickly if the save menu closed just before the `Saved` event fired.
This patch adds a short grace period before declaring the save failed.

## What changed
- adds a 5-tick grace period after the save menu closes
- only declares failure if `Saved` still does not fire after that delay
- resets the internal checkpoint state cleanly
- keeps the player-facing compatibility warning
- clears the temporary close-counter whenever state changes away from waiting

## Files included
- `ModEntry.cs`
- `i18n/default.json`

## Apply
Replace the matching files in your source project, then rebuild.

Recommended build command:
`dotnet build -c Release -p:EnableModDeploy=false`
