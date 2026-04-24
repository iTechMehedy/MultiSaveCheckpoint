using StardewModdingAPI;
using StardewValley;

namespace MultiSaveCheckpoint.Services;

internal sealed class CheckpointStartGuard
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

    public CheckpointStartGuard(IModHelper helper, IMonitor monitor)
    {
        this.helper = helper;
        this.monitor = monitor;
    }

    public bool CanStart(out string errorKey)
    {
        errorKey = string.Empty;

        if (!Context.IsMainPlayer)
            return BlockedBy("error.host-only", out errorKey);

        if (Game1.activeClickableMenu is not null)
            return BlockedBy("error.close-menus", out errorKey);

        if (Game1.currentMinigame is not null)
            return BlockedBy("error.minigame", out errorKey);

        if (Game1.dialogueUp)
            return BlockedBy("error.dialogue", out errorKey);

        if (Game1.fadeToBlack)
            return BlockedBy("error.fade", out errorKey);

        if (Game1.eventUp || Game1.CurrentEvent is not null)
            return BlockedBy("error.event", out errorKey);

        string? incompatibleModName = this.GetKnownIncompatibleLoadedModName();
        if (incompatibleModName is not null)
        {
            this.monitor.Log(
                $"Checkpoint saving was blocked because the loaded mod '{incompatibleModName}' is known to break mid-day save serialization.",
                LogLevel.Warn
            );

            return BlockedBy("error.known-incompatible-mod", out errorKey);
        }

        string? incompatibleRuntimeType = this.GetKnownIncompatibleRuntimeTypeName();
        if (incompatibleRuntimeType is not null)
        {
            this.monitor.Log(
                $"Checkpoint saving was blocked because the current world contains the known incompatible runtime type '{incompatibleRuntimeType}'.",
                LogLevel.Warn
            );

            return BlockedBy("error.known-incompatible-runtime", out errorKey);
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
                string? typeName = character.GetType().FullName;
                if (typeName is not null && KnownIncompatibleRuntimeTypeNames.Contains(typeName))
                    return typeName;
            }
        }

        return null;
    }

    private static bool BlockedBy(string errorKey, out string key)
    {
        key = errorKey;
        return false;
    }
}
