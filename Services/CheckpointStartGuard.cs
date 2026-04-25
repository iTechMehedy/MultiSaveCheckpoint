using MultiSaveCheckpoint.Infrastructure;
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

    public int KnownIncompatibleModCount => KnownIncompatibleModNames.Count;
    public int KnownIncompatibleRuntimeTypeCount => KnownIncompatibleRuntimeTypeNames.Count;

    public bool CanStart(out string errorKey)
    {
        errorKey = string.Empty;

        if (!Context.IsMainPlayer)
            return this.BlockedBy("error.host-only", "[MSC-PRE-005] Checkpoint start blocked. In multiplayer, only the host/main player can create checkpoint saves.", out errorKey);

        if (Game1.activeClickableMenu is not null)
            return this.BlockedBy("error.close-menus", $"[MSC-PRE-006] Checkpoint start blocked. Another menu is already open. ActiveMenuType='{Game1.activeClickableMenu.GetType().FullName}'.", out errorKey);

        if (Game1.currentMinigame is not null)
            return this.BlockedBy("error.minigame", $"[MSC-PRE-007] Checkpoint start blocked. A minigame is active. MinigameType='{Game1.currentMinigame.GetType().FullName}'.", out errorKey);

        if (Game1.dialogueUp)
            return this.BlockedBy("error.dialogue", "[MSC-PRE-008] Checkpoint start blocked. Dialogue is currently open.", out errorKey);

        if (Game1.fadeToBlack)
            return this.BlockedBy("error.fade", "[MSC-PRE-009] Checkpoint start blocked. Screen transition/fade is active.", out errorKey);

        if (Game1.eventUp || Game1.CurrentEvent is not null)
            return this.BlockedBy("error.event", $"[MSC-PRE-010] Checkpoint start blocked. Event is active. EventUp={Game1.eventUp}, CurrentEventPresent={Game1.CurrentEvent is not null}.", out errorKey);

        string? incompatibleModName = this.GetKnownIncompatibleLoadedModName();
        if (incompatibleModName is not null)
            return this.BlockedBy("error.known-incompatible-mod", $"[MSC-PRE-011] Checkpoint start blocked. Loaded mod is known to break mid-day save serialization. ModName='{incompatibleModName}'.", out errorKey);

        string? incompatibleRuntimeType = this.GetKnownIncompatibleRuntimeTypeName();
        if (incompatibleRuntimeType is not null)
            return this.BlockedBy("error.known-incompatible-runtime", $"[MSC-PRE-012] Checkpoint start blocked. Current world contains a known incompatible runtime object. Type='{incompatibleRuntimeType}'.", out errorKey);

        this.monitor.Log($"[MSC-PRE-000] Checkpoint preflight passed. SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.", LogLevel.Trace);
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

    private bool BlockedBy(string key, string reason, out string errorKey)
    {
        errorKey = key;
        this.monitor.Log($"{reason} SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.", LogLevel.Warn);
        return false;
    }
}
