using System.Reflection;
using MultiSaveCheckpoint.Infrastructure;
using MultiSaveCheckpoint.Models;
using StardewModdingAPI;
using StardewValley;

namespace MultiSaveCheckpoint.Services;

internal sealed class CheckpointWorkflow
{
    private readonly IMonitor monitor;
    private readonly IModRegistry modRegistry;
    private readonly PlayerNotifier notifier;
    private readonly CheckpointStartGuard guard;
    private readonly MultiSaveIntegration multiSave;
    private readonly SaveMenuLauncher saveMenu;

    private CheckpointState state = CheckpointState.Idle;
    private DateTime stateStartedUtc = DateTime.MinValue;
    private DateTime lastStartAttemptUtc = DateTime.MinValue;
    private int ticksSinceSaveMenuClosed;

    public CheckpointWorkflow(
        IMonitor monitor,
        IModRegistry modRegistry,
        PlayerNotifier notifier,
        CheckpointStartGuard guard,
        MultiSaveIntegration multiSave,
        SaveMenuLauncher saveMenu)
    {
        this.monitor = monitor;
        this.modRegistry = modRegistry;
        this.notifier = notifier;
        this.guard = guard;
        this.multiSave = multiSave;
        this.saveMenu = saveMenu;
    }

    public void TryStart()
    {
        if (this.IsCoolingDown())
            return;

        this.lastStartAttemptUtc = DateTime.UtcNow;

        if (this.state != CheckpointState.Idle)
        {
            this.notifier.Error("error.already-running");
            return;
        }

        if (!this.guard.CanStart(out string guardErrorKey))
        {
            this.notifier.Error(guardErrorKey);
            return;
        }

        this.ResolveExternalHooks();

        if (!this.HasRequiredIntegrations())
            return;

        this.OpenVanillaSaveMenu();
    }

    public void Update()
    {
        if (this.state == CheckpointState.Idle)
            return;

        if (this.DetectFailedVanillaSave())
            return;

        if (DateTime.UtcNow - this.stateStartedUtc < ModConstants.SaveTimeout)
            return;

        this.monitor.Log($"Checkpoint save timed out while in state '{this.state}'. Resetting internal state.", LogLevel.Warn);
        this.notifier.Error("error.timeout");
        this.Reset();
    }

    public void OnVanillaSaveCompleted()
    {
        if (this.state != CheckpointState.WaitingForVanillaSave)
            return;

        this.CreateMultiSaveBackup();
    }

    public void Reset()
    {
        this.SetState(CheckpointState.Idle);
    }

    public void ResolveExternalHooks()
    {
        this.saveMenu.Resolve();
        this.multiSave.Resolve();
    }

    public void LogStartupDetails(string modName, string modVersion)
    {
        bool gmcmLoaded = this.modRegistry.Get(ModConstants.GmcmUniqueId) is not null;
        string? incompatibleModName = this.guard.GetKnownIncompatibleLoadedModName();

        this.monitor.Log($"{modName} {modVersion} loaded.", LogLevel.Info);
        this.monitor.Log($"GMCM detected: {gmcmLoaded}", LogLevel.Trace);
        this.saveMenu.LogDiagnostics();
        this.multiSave.LogDiagnostics();

        if (incompatibleModName is null)
            return;

        this.monitor.Log(
            $"Known incompatible mod detected for mid-day checkpoint saving: {incompatibleModName}. Checkpoint hotkey will be blocked while it is installed.",
            LogLevel.Warn
        );
    }

    private void OpenVanillaSaveMenu()
    {
        try
        {
            this.SetState(CheckpointState.WaitingForVanillaSave);
            this.saveMenu.Open();

            this.notifier.Info("message.saving");
            this.monitor.Log("Opened the vanilla save menu for a checkpoint save.", LogLevel.Info);
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Failed to open the vanilla save menu: {ex}", LogLevel.Error);
            this.notifier.Error("error.open-save-menu");
            this.Reset();
        }
    }

    private bool HasRequiredIntegrations()
    {
        if (!this.saveMenu.IsResolved)
        {
            this.monitor.Log("Could not find StardewValley.Menus.SaveGameMenu. The game may have changed its save UI internals.", LogLevel.Error);
            this.notifier.Error("error.save-menu-not-found");
            return false;
        }

        if (!this.multiSave.IsLoaded)
        {
            this.monitor.Log("Required dependency recon88.MultiSave is not loaded.", LogLevel.Error);
            this.notifier.Error("error.multisave-not-loaded");
            return false;
        }

        if (!this.multiSave.HasBackupHook)
        {
            this.monitor.Log("Could not find Multi Save - Continued's internal backup method. Make sure the installed version is supported.", LogLevel.Error);
            this.notifier.Error("error.multisave-hook-missing");
            return false;
        }

        return true;
    }

    private void CreateMultiSaveBackup()
    {
        this.SetState(CheckpointState.CreatingMultiSaveBackup);

        try
        {
            this.monitor.Log("Vanilla save finished. Asking Multi Save - Continued to create a backup save point.", LogLevel.Info);
            this.multiSave.CreateBackup();
            this.notifier.Info("message.created");
        }
        catch (TargetInvocationException ex)
        {
            Exception root = ex.InnerException ?? ex;
            this.monitor.Log($"Checkpoint backup failed: {root}", LogLevel.Error);
            this.notifier.Error("error.multisave-backup");
        }
        catch (Exception ex)
        {
            this.monitor.Log($"Checkpoint backup failed: {ex}", LogLevel.Error);
            this.notifier.Error("error.multisave-backup");
        }
        finally
        {
            this.Reset();
        }
    }

    private bool DetectFailedVanillaSave()
    {
        if (this.state != CheckpointState.WaitingForVanillaSave)
            return false;

        if (Game1.activeClickableMenu is not null)
        {
            this.ticksSinceSaveMenuClosed = 0;
            return false;
        }

        this.ticksSinceSaveMenuClosed++;
        if (this.ticksSinceSaveMenuClosed <= ModConstants.SaveFailureGraceTicks)
            return false;

        this.monitor.Log(
            "Vanilla save menu closed and the Saved event did not fire within the grace period. " +
            "The checkpoint save likely failed because another mod blocked serialization.",
            LogLevel.Warn
        );

        this.notifier.Error("error.save-failed");
        this.Reset();
        return true;
    }

    private bool IsCoolingDown()
    {
        return DateTime.UtcNow - this.lastStartAttemptUtc < ModConstants.ButtonCooldown;
    }

    private void SetState(CheckpointState newState)
    {
        this.state = newState;
        this.stateStartedUtc = DateTime.UtcNow;

        if (newState != CheckpointState.WaitingForVanillaSave)
            this.ticksSinceSaveMenuClosed = 0;
    }
}
