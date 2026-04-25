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
            this.monitor.Log(
                $"[MSC-PRE-001] Checkpoint start blocked. CurrentState='{this.state}', ExpectedState='{CheckpointState.Idle}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Warn
            );
            this.notifier.Warn("error.already-running");
            return;
        }

        if (!this.guard.CanStart(out string guardErrorKey))
        {
            this.notifier.Warn(guardErrorKey);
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

        TimeSpan elapsed = DateTime.UtcNow - this.stateStartedUtc;
        if (elapsed < ModConstants.SaveTimeout)
            return;

        this.monitor.Log(
            $"[MSC-SAVE-003] Checkpoint timeout. State='{this.state}', ElapsedMs={(int)elapsed.TotalMilliseconds}, TimeoutMs={(int)ModConstants.SaveTimeout.TotalMilliseconds}, SaveFolder='{DiagnosticContext.CurrentSaveFolder}'. Resetting workflow state.",
            LogLevel.Warn
        );
        this.notifier.Warn("error.timeout");
        this.Reset();
    }

    public void OnVanillaSaveCompleted()
    {
        if (this.state != CheckpointState.WaitingForVanillaSave)
        {
            this.monitor.Log(
                $"[MSC-SAVE-005] Ignoring Saved event because no checkpoint save is waiting. CurrentState='{this.state}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Trace
            );
            return;
        }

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

        this.monitor.Log($"[MSC-INIT-001] {modName} {modVersion} loaded.", LogLevel.Info);
        this.monitor.Log($"[MSC-INIT-002] GMCM detected: {gmcmLoaded} (mod id: {ModConstants.GmcmUniqueId})", LogLevel.Trace);
        this.saveMenu.LogDiagnostics();
        this.multiSave.LogDiagnostics();
        this.monitor.Log($"[MSC-INIT-006] Current save folder: '{DiagnosticContext.CurrentSaveFolder}'", LogLevel.Trace);
        this.monitor.Log(
            $"[MSC-INIT-007] Runtime guard configured. KnownIncompatibleMods={this.guard.KnownIncompatibleModCount}, KnownIncompatibleRuntimeTypes={this.guard.KnownIncompatibleRuntimeTypeCount}.",
            LogLevel.Trace
        );

        if (incompatibleModName is null)
            return;

        this.monitor.Log(
            $"[MSC-INIT-008] Known incompatible mod detected at startup. ModName='{incompatibleModName}'. Checkpoint hotkey will be blocked while it is installed.",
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
            this.monitor.Log(
                $"[MSC-SAVE-001] Checkpoint started. Opened vanilla SaveGameMenu and waiting for SMAPI Saved event. SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            this.monitor.Log(
                $"[MSC-SAVE-002] Failed to open vanilla SaveGameMenu. SaveFolder='{DiagnosticContext.CurrentSaveFolder}'. Exception: {ex}",
                LogLevel.Error
            );
            this.notifier.Warn("error.open-save-menu");
            this.Reset();
        }
    }

    private bool HasRequiredIntegrations()
    {
        if (!this.saveMenu.IsResolved)
        {
            this.monitor.Log(
                $"[MSC-PRE-002] Checkpoint start blocked. Vanilla save menu type could not be resolved. ExpectedType='{ModConstants.SaveMenuTypeName}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Error
            );
            this.notifier.Warn("error.save-menu-not-found");
            return false;
        }

        if (!this.multiSave.IsLoaded)
        {
            this.monitor.Log(
                $"[MSC-PRE-003] Checkpoint start blocked. Required dependency is missing. ExpectedModId='{ModConstants.MultiSaveUniqueId}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Error
            );
            this.notifier.Warn("error.multisave-not-loaded");
            return false;
        }

        if (!this.multiSave.HasBackupHook)
        {
            this.monitor.Log(
                $"[MSC-PRE-004] Checkpoint start blocked. Multi Save backup hook could not be resolved. ExpectedType='{ModConstants.MultiSaveTypeName}', Method='SaveBackup', LoadedModPresent={this.multiSave.IsLoaded}, SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Error
            );
            this.notifier.Warn("error.multisave-hook-missing");
            return false;
        }

        return true;
    }

    private void CreateMultiSaveBackup()
    {
        this.SetState(CheckpointState.CreatingMultiSaveBackup);

        try
        {
            this.monitor.Log(
                $"[MSC-MS-001] Vanilla save finished. Calling Multi Save - Continued backup hook. SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Info
            );
            this.multiSave.CreateBackup();
            this.monitor.Log(
                $"[MSC-MS-002] Multi Save backup hook completed. SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Info
            );
            this.notifier.Info("message.created");
        }
        catch (TargetInvocationException ex)
        {
            Exception root = ex.InnerException ?? ex;
            this.monitor.Log(
                $"[MSC-MS-003] Multi Save backup hook threw. SaveFolder='{DiagnosticContext.CurrentSaveFolder}'. RootException: {root}",
                LogLevel.Error
            );
            this.notifier.Warn("error.multisave-backup");
        }
        catch (Exception ex)
        {
            this.monitor.Log(
                $"[MSC-MS-004] Multi Save backup failed before or during invocation. SaveFolder='{DiagnosticContext.CurrentSaveFolder}'. Exception: {ex}",
                LogLevel.Error
            );
            this.notifier.Warn("error.multisave-backup");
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
            $"[MSC-SAVE-004] Vanilla SaveGameMenu closed but SMAPI Saved event did not fire within the grace period. GraceTicks={ModConstants.SaveFailureGraceTicks}, SaveFolder='{DiagnosticContext.CurrentSaveFolder}'. Common causes: save serialization failed, another mod aborted saving, or the menu was closed unexpectedly.",
            LogLevel.Warn
        );

        this.notifier.Warn("error.save-failed");
        this.Reset();
        return true;
    }

    private bool IsCoolingDown()
    {
        return DateTime.UtcNow - this.lastStartAttemptUtc < ModConstants.ButtonCooldown;
    }

    private void SetState(CheckpointState newState)
    {
        CheckpointState oldState = this.state;
        this.state = newState;
        this.stateStartedUtc = DateTime.UtcNow;

        if (newState != CheckpointState.WaitingForVanillaSave)
            this.ticksSinceSaveMenuClosed = 0;

        if (oldState != newState)
            this.monitor.Log($"[MSC-STATE-001] State changed: {oldState} -> {newState}.", LogLevel.Trace);
    }
}
