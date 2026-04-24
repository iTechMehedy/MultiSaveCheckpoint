using StardewModdingAPI;
using StardewValley;

namespace MultiSaveCheckpoint.Services;

internal sealed class CheckpointGuard
{
    private static readonly HashSet<string> KnownIncompatibleModNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Unlockable Bundles"
    };

    private static readonly HashSet<string> KnownIncompatibleRuntimeTypeNames = new(StringComparer.Ordinal)
    {
        "FarmTypeManager.Monsters.MummyFTM"
    };

    private readonly IModHelper helper;
    private readonly IMonitor monitor;

    public CheckpointGuard(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;
    }

    public bool CanStart(out string errorKey)
    {
        errorKey = string.Empty;

        if (!Context.IsMainPlayer)
            return this.Fail("error.host-only", out errorKey);

        if (Game1.activeClickableMenu is not null)
            return this.Fail("error.close-menus", out errorKey);

        if (Game1.currentMinigame is not null)
            return this.Fail("error.minigame", out errorKey);

        if (Game1.dialogueUp)
            return this.Fail("error.dialogue", out errorKey);

        if (Game1.fadeToBlack)
            return this.Fail("error.fade", out errorKey);

        if (Game1.eventUp || Game1.CurrentEvent is not null)
            return this.Fail("error.event", out errorKey);

        string? incompatibleModName = this.GetKnownIncompatibleLoadedModName();
        if (incompatibleModName is not null)
        {
            this.monitor.Log(
                $"Checkpoint saving was blocked because the loaded mod '{incompatibleModName}' is known to break mid-day save serialization.",
                LogLevel.Warn
            );

            return this.Fail("error.known-incompatible-mod", out errorKey);
        }

        string? incompatibleRuntimeType = this.GetKnownIncompatibleRuntimeTypeName();
        if (incompatibleRuntimeType is not null)
        {
            this.monitor.Log(
                $"Checkpoint saving was blocked because the current world contains the known incompatible runtime type '{incompatibleRuntimeType}'.",
                LogLevel.Warn
            );

            return this.Fail("error.known-incompatible-runtime", out errorKey);
        }

        return true;
    }

    public string? GetKnownIncompatibleLoadedModName()
    {
        foreach (IManifest manifest in this.helper.ModRegistry.GetAll().Select(mod => mod.Manifest))
        {
            if (KnownIncompatibleModNames.Contains(manifest.Name))
                return manifest.Name;
        }

        return null;
    }

    private string? GetKnownIncompatibleRuntimeTypeName()
    {
        foreach (GameLocation location in Game1.locations)
        {
            foreach (NPC character in location.characters)
            {
                string? fullName = character.GetType().FullName;
                if (fullName is not null && KnownIncompatibleRuntimeTypeNames.Contains(fullName))
                    return fullName;
            }
        }

        return null;
    }

    private bool Fail(string key, out string errorKey)
    {
        errorKey = key;
        return false;
    }
}
