using MultiSaveCheckpoint.Infrastructure;
using StardewModdingAPI;
using StardewValley;

namespace MultiSaveCheckpoint.Services;

internal sealed class CheckpointStartGuard
{
    private sealed record IncompatibleModRule(string Label, string? UniqueId, string? LegacyName);

    private static readonly IncompatibleModRule[] KnownIncompatibleMods =
    {
        new(Label: "Unlockable Bundles", UniqueId: ModConstants.UnlockableBundlesUniqueId, LegacyName: "Unlockable Bundles")
    };

    private static readonly HashSet<string> KnownIncompatibleRuntimeTypeNames = new(StringComparer.Ordinal)
    {
        "FarmTypeManager.Monsters.MummyFTM"
    };

    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly Func<ModConfig> getConfig;

    public CheckpointStartGuard(IModHelper helper, IMonitor monitor, Func<ModConfig> getConfig)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.getConfig = getConfig;
    }

    public int KnownIncompatibleModCount => KnownIncompatibleMods.Length;
    public int KnownIncompatibleRuntimeTypeCount => KnownIncompatibleRuntimeTypeNames.Count;

    public bool CanStart(out string errorKey)
    {
        errorKey = string.Empty;
        ModConfig config = this.getConfig();

        if (!Context.IsWorldReady)
            return this.BlockedBy("error.world-not-ready", "[MSC-PRE-014] Checkpoint start blocked. No save is currently loaded.", out errorKey);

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

        if (config.BlockKnownIncompatibleMods)
        {
            string? incompatibleModLabel = this.GetKnownIncompatibleLoadedModLabel();
            if (incompatibleModLabel is not null)
                return this.BlockedBy("error.known-incompatible-mod", $"[MSC-PRE-011] Checkpoint start blocked. Loaded mod is known to break mid-day save serialization. Mod='{incompatibleModLabel}'.", out errorKey);
        }

        if (config.BlockKnownIncompatibleRuntimeObjects)
        {
            string? incompatibleRuntimeObjectLabel = this.GetKnownIncompatibleRuntimeObjectLabel();
            if (incompatibleRuntimeObjectLabel is not null)
                return this.BlockedBy("error.known-incompatible-runtime", $"[MSC-PRE-012] Checkpoint start blocked. Current world contains a known incompatible runtime object. Object='{incompatibleRuntimeObjectLabel}'.", out errorKey);
        }

        this.monitor.Log($"[MSC-PRE-000] Checkpoint preflight passed. SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.", LogLevel.Trace);
        return true;
    }

    public string? GetKnownIncompatibleLoadedModLabel()
    {
        foreach (IManifest manifest in this.helper.ModRegistry.GetAll().Select(mod => mod.Manifest))
        {
            foreach (IncompatibleModRule rule in KnownIncompatibleMods)
            {
                bool uniqueIdMatch = !string.IsNullOrWhiteSpace(rule.UniqueId)
                    && string.Equals(manifest.UniqueID, rule.UniqueId, StringComparison.OrdinalIgnoreCase);

                bool legacyNameMatch = !string.IsNullOrWhiteSpace(rule.LegacyName)
                    && string.Equals(manifest.Name, rule.LegacyName, StringComparison.OrdinalIgnoreCase);

                if (uniqueIdMatch || legacyNameMatch)
                    return $"{rule.Label} (UniqueID='{manifest.UniqueID}', Name='{manifest.Name}')";
            }
        }

        return null;
    }

    private string? GetKnownIncompatibleRuntimeObjectLabel()
    {
        foreach (GameLocation location in Game1.locations)
        {
            foreach (NPC character in location.characters)
            {
                string? typeName = character.GetType().FullName;
                if (typeName is not null && KnownIncompatibleRuntimeTypeNames.Contains(typeName))
                    return $"Type='{typeName}', Location='{location.NameOrUniqueName}', CharacterName='{character.Name}'";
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
