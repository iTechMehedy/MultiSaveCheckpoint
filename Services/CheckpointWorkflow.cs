using System.Reflection;
using MultiSaveCheckpoint.Infrastructure;
using MultiSaveCheckpoint.Models;
using StardewModdingAPI;
using StardewValley.Menus;

namespace MultiSaveCheckpoint.Services;

internal sealed class CheckpointWorkflow
{
    private const int AutomaticBackupRetrySeconds = 60;

    private readonly IMonitor monitor;
    private readonly PlayerNotifier notifier;
    private readonly CheckpointStartGuard guard;
    private readonly MultiSaveIntegration multiSave;
    private readonly SaveMenuLauncher saveMenu;
    private readonly SaveSessionTracker saveSessionTracker;
    private readonly Func<ModConfig> getConfig;

    private CheckpointState state = CheckpointState.Idle;
    private DateTime stateStartedUtc = DateTime.MinValue;
    private DateTime lastStartedUtc = DateTime.MinValue;
    private DateTime nextAutomaticBackupUtc = DateTime.MinValue;
    private bool currentCheckpointIsAutomatic;

    public CheckpointWorkflow(
        IMonitor monitor,
        PlayerNotifier notifier,
        CheckpointStartGuard guard,
        MultiSaveIntegration multiSave,
        SaveMenuLauncher saveMenu,
        SaveSessionTracker saveSessionTracker,
        Func<ModConfig> getConfig)
    {
        this.monitor = monitor;
        this.notifier = notifier;
        this.guard = guard;
        this.multiSave = multiSave;
        this.saveMenu = saveMenu;
        this.saveSessionTracker = saveSessionTracker;
        this.getConfig = getConfig;
    }

    public void TryStart()
    {
        this.TryStart(isAutomatic: false);
    }

    public void Update()
    {
        if (this.state == CheckpointState.Idle)
        {
            this.UpdateAutomaticBackups();
            return;
        }

        if (!this.getConfig().EnableMod)
        {
            this.monitor.Log("[MSC-STATE-002] Active checkpoint workflow canceled because the mod was disabled in config.", LogLevel.Warn);
            this.notifier.Warn("error.mod-disabled");
            this.Reset();
            return;
        }

        this.saveSessionTracker.UpdateMenuLifecycle();

        if (this.TryFinalizeCompletedSave())
            return;

        if (this.DetectFailedVanillaSave())
            return;

        TimeSpan elapsed = DateTime.UtcNow - this.stateStartedUtc;
        TimeSpan saveTimeout = this.getConfig().SaveTimeout;
        if (elapsed < saveTimeout)
            return;

        this.monitor.Log(
            $"[MSC-SAVE-003] Checkpoint timeout. State='{this.state}', Trigger='{this.CurrentTriggerLabel}', ElapsedMs={(int)elapsed.TotalMilliseconds}, TimeoutMs={(int)saveTimeout.TotalMilliseconds}, SaveFolder='{DiagnosticContext.CurrentSaveFolder}'. Resetting workflow state.",
            LogLevel.Warn
        );
        this.notifier.Warn("error.timeout");

        if (this.currentCheckpointIsAutomatic)
            this.ScheduleAutomaticBackupRetry("checkpoint timeout");

        this.Reset();
    }

    public void OnVanillaSaveCompleted()
    {
        if (!this.getConfig().EnableMod)
            return;

        if (this.state != CheckpointState.WaitingForVanillaSave || !this.saveSessionTracker.HasActiveSession)
        {
            this.monitor.Log(
                $"[MSC-SAVE-005] Ignoring Saved event because no tracked checkpoint save is waiting. CurrentState='{this.state}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Trace
            );
            return;
        }

        this.saveSessionTracker.MarkSaved(DateTime.UtcNow, out bool menuClosed);
        this.monitor.Log(
            $"[MSC-SAVE-007] Saved event received for the active checkpoint session. Trigger='{this.CurrentTriggerLabel}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}', MenuClosed={menuClosed}.",
            LogLevel.Trace
        );
    }

    public void Reset()
    {
        this.saveSessionTracker.Reset();
        this.currentCheckpointIsAutomatic = false;
        this.SetState(CheckpointState.Idle);
    }

    public void ResetAutomaticBackupTimer()
    {
        ModConfig config = this.getConfig();
        if (!config.EnableMod || !config.EnableAutomaticBackups || !Context.IsWorldReady)
        {
            this.nextAutomaticBackupUtc = DateTime.MinValue;
            return;
        }

        this.nextAutomaticBackupUtc = DateTime.UtcNow + config.AutomaticBackupInterval;
        this.monitor.Log(
            $"[MSC-AUTO-004] Automatic backup timer scheduled. IntervalMinutes={config.AutomaticBackupIntervalMinutes}, NextAutomaticBackupUtc='{this.nextAutomaticBackupUtc:O}'.",
            LogLevel.Trace
        );
    }

    public void ClearAutomaticBackupTimer()
    {
        this.nextAutomaticBackupUtc = DateTime.MinValue;
    }

    public void ResolveExternalHooks()
    {
        this.saveMenu.Resolve();
        this.multiSave.Resolve();
    }

    public void LogStartupDetails(string modName, string modVersion, bool gmcmLoaded)
    {
        ModConfig config = this.getConfig();
        string? incompatibleModLabel = this.guard.GetKnownIncompatibleLoadedModLabel();

        this.monitor.Log($"[MSC-INIT-001] {modName} {modVersion} loaded.", LogLevel.Info);
        this.monitor.Log($"[MSC-INIT-002] GMCM detected: {gmcmLoaded} (mod id: {ModConstants.GmcmUniqueId})", LogLevel.Trace);
        this.saveMenu.LogDiagnostics();
        this.multiSave.LogDiagnostics();
        this.monitor.Log($"[MSC-INIT-006] Current save folder: '{DiagnosticContext.CurrentSaveFolder}'", LogLevel.Trace);
        this.monitor.Log(
            $"[MSC-INIT-007] Runtime guard configured. Enabled={config.EnableMod}, AutomaticBackupsEnabled={config.EnableAutomaticBackups}, AutomaticBackupIntervalMinutes={config.AutomaticBackupIntervalMinutes}, KnownIncompatibleMods={this.guard.KnownIncompatibleModCount}, KnownIncompatibleRuntimeTypes={this.guard.KnownIncompatibleRuntimeTypeCount}, BlockKnownIncompatibleMods={config.BlockKnownIncompatibleMods}, BlockKnownIncompatibleRuntimeObjects={config.BlockKnownIncompatibleRuntimeObjects}, ButtonCooldownMs={(int)config.ButtonCooldown.TotalMilliseconds}, SaveTimeoutMs={(int)config.SaveTimeout.TotalMilliseconds}, SaveCompletionGraceMs={(int)config.SaveCompletionGracePeriod.TotalMilliseconds}.",
            LogLevel.Trace
        );

        if (!config.EnableMod)
        {
            this.monitor.Log("[MSC-INIT-009] Mod is disabled in config. Hotkey and automatic backups will be ignored until EnableMod is set to true.", LogLevel.Info);
            return;
        }

        if (!config.BlockKnownIncompatibleMods || incompatibleModLabel is null)
            return;

        this.monitor.Log(
            $"[MSC-INIT-008] Known incompatible mod detected at startup. Mod='{incompatibleModLabel}'. Checkpoint hotkey and automatic backups will be blocked while it is installed unless BlockKnownIncompatibleMods is disabled.",
            LogLevel.Warn
        );
    }

    private string CurrentTriggerLabel => this.currentCheckpointIsAutomatic ? "automatic backup" : "manual hotkey";

    private bool TryStart(bool isAutomatic)
    {
        if (!this.getConfig().EnableMod)
        {
            this.monitor.Log(isAutomatic
                ? "[MSC-AUTO-002] Automatic backup skipped because the mod is disabled in config."
                : "[MSC-PRE-013] Checkpoint start blocked because the mod is disabled in config.", LogLevel.Trace);
            return false;
        }

        if (this.state != CheckpointState.Idle)
        {
            string message = $"Checkpoint start blocked. CurrentState='{this.state}', ExpectedState='{CheckpointState.Idle}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.";
            this.monitor.Log(isAutomatic ? $"[MSC-AUTO-002] Automatic backup due but blocked. {message}" : $"[MSC-PRE-001] {message}", LogLevel.Warn);

            if (!isAutomatic)
                this.notifier.Warn("error.already-running");

            return false;
        }

        if (this.IsCoolingDown())
        {
            if (isAutomatic)
                this.monitor.Log("[MSC-AUTO-002] Automatic backup due but blocked by checkpoint cooldown. It will retry later.", LogLevel.Trace);

            return false;
        }

        if (!this.guard.CanStart(out string guardErrorKey))
        {
            if (isAutomatic)
                this.monitor.Log($"[MSC-AUTO-002] Automatic backup due but preflight blocked it. ErrorKey='{guardErrorKey}'. It will retry later.", LogLevel.Trace);
            else
                this.notifier.Warn(guardErrorKey);

            return false;
        }

        this.ResolveExternalHooks();

        if (!this.HasRequiredIntegrations(isAutomatic))
            return false;

        this.OpenVanillaSaveMenu(isAutomatic);
        return true;
    }

    private void UpdateAutomaticBackups()
    {
        ModConfig config = this.getConfig();
        if (!config.EnableMod || !config.EnableAutomaticBackups || !Context.IsWorldReady)
        {
            this.nextAutomaticBackupUtc = DateTime.MinValue;
            return;
        }

        if (this.nextAutomaticBackupUtc == DateTime.MinValue)
        {
            this.ResetAutomaticBackupTimer();
            return;
        }

        if (DateTime.UtcNow < this.nextAutomaticBackupUtc)
            return;

        this.monitor.Log(
            $"[MSC-AUTO-001] Automatic backup interval reached. Starting checkpoint. IntervalMinutes={config.AutomaticBackupIntervalMinutes}.",
            LogLevel.Info
        );

        if (!this.TryStart(isAutomatic: true))
            this.ScheduleAutomaticBackupRetry("preflight blocked automatic backup");
    }

    private void OpenVanillaSaveMenu(bool isAutomatic)
    {
        try
        {
            this.currentCheckpointIsAutomatic = isAutomatic;
            IClickableMenu menuInstance = this.saveMenu.Open();
            this.saveSessionTracker.Start(menuInstance);
            this.lastStartedUtc = DateTime.UtcNow;
            this.SetState(CheckpointState.WaitingForVanillaSave);

            this.notifier.Info("message.saving");
            this.monitor.Log(
                $"[MSC-SAVE-001] Checkpoint started. Trigger='{this.CurrentTriggerLabel}'. Opened tracked vanilla SaveGameMenu and waiting for Saved event plus menu close. SaveFolder='{DiagnosticContext.CurrentSaveFolder}', MenuType='{menuInstance.GetType().FullName}'.",
                LogLevel.Info
            );
        }
        catch (Exception ex)
        {
            this.monitor.Log(
                $"[MSC-SAVE-002] Failed to open vanilla SaveGameMenu. Trigger='{this.CurrentTriggerLabel}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'. Exception: {ex}",
                LogLevel.Error
            );

            if (!isAutomatic)
                this.notifier.Warn("error.open-save-menu");
            else
                this.ScheduleAutomaticBackupRetry("save menu failed to open");

            this.Reset();
        }
    }

    private bool HasRequiredIntegrations(bool isAutomatic)
    {
        if (!this.saveMenu.IsResolved)
        {
            this.monitor.Log(
                $"[MSC-PRE-002] Checkpoint start blocked. Vanilla save menu type/constructor could not be resolved. ExpectedType='{ModConstants.SaveMenuTypeName}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Error
            );

            if (!isAutomatic)
                this.notifier.Warn("error.save-menu-not-found");

            return false;
        }

        if (!this.multiSave.IsLoaded)
        {
            this.monitor.Log(
                $"[MSC-PRE-003] Checkpoint start blocked. Required dependency is missing. ExpectedModId='{ModConstants.MultiSaveUniqueId}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Error
            );

            if (!isAutomatic)
                this.notifier.Warn("error.multisave-not-loaded");

            return false;
        }

        if (!this.multiSave.HasBackupHook)
        {
            this.monitor.Log(
                $"[MSC-PRE-004] Checkpoint start blocked. Multi Save backup hook could not be resolved. ExpectedType='{ModConstants.MultiSaveTypeName}', Method='SaveBackup', LoadedModPresent={this.multiSave.IsLoaded}, SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Error
            );

            if (!isAutomatic)
                this.notifier.Warn("error.multisave-hook-missing");

            return false;
        }

        return true;
    }

    private void CreateMultiSaveBackup()
    {
        bool wasAutomatic = this.currentCheckpointIsAutomatic;
        this.SetState(CheckpointState.CreatingMultiSaveBackup);

        try
        {
            this.monitor.Log(
                $"[MSC-MS-001] Tracked vanilla save completed. Trigger='{this.CurrentTriggerLabel}'. Calling Multi Save - Continued backup hook. SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Info
            );
            this.multiSave.CreateBackup();
            this.monitor.Log(
                $"[MSC-MS-002] Multi Save backup hook completed. Trigger='{this.CurrentTriggerLabel}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
                LogLevel.Info
            );
            this.notifier.Info("message.created");
            this.ResetAutomaticBackupTimer();
        }
        catch (TargetInvocationException ex)
        {
            Exception root = ex.InnerException ?? ex;
            this.monitor.Log(
                $"[MSC-MS-003] Multi Save backup hook threw. Trigger='{this.CurrentTriggerLabel}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'. RootException: {root}",
                LogLevel.Error
            );
            this.notifier.Warn("error.multisave-backup");

            if (wasAutomatic)
                this.ScheduleAutomaticBackupRetry("Multi Save backup hook threw");
        }
        catch (Exception ex)
        {
            this.monitor.Log(
                $"[MSC-MS-004] Multi Save backup failed before or during invocation. Trigger='{this.CurrentTriggerLabel}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'. Exception: {ex}",
                LogLevel.Error
            );
            this.notifier.Warn("error.multisave-backup");

            if (wasAutomatic)
                this.ScheduleAutomaticBackupRetry("Multi Save backup failed");
        }
        finally
        {
            this.Reset();
        }
    }

    private bool TryFinalizeCompletedSave()
    {
        if (this.state != CheckpointState.WaitingForVanillaSave || !this.saveSessionTracker.IsReadyToFinalize)
            return false;

        SaveSession session = this.saveSessionTracker.CurrentSession!;
        this.monitor.Log(
            $"[MSC-SAVE-009] Tracked save session is complete. Trigger='{this.CurrentTriggerLabel}', MenuClosedUtc='{session.MenuClosedUtc:O}', SavedEventUtc='{session.SavedEventUtc:O}', SaveFolder='{DiagnosticContext.CurrentSaveFolder}'.",
            LogLevel.Trace
        );

        this.CreateMultiSaveBackup();
        return true;
    }

    private bool DetectFailedVanillaSave()
    {
        if (this.state != CheckpointState.WaitingForVanillaSave)
            return false;

        TimeSpan gracePeriod = this.getConfig().SaveCompletionGracePeriod;
        if (!this.saveSessionTracker.HasSaveFailed(gracePeriod, out TimeSpan elapsedSinceClose))
            return false;

        this.monitor.Log(
            $"[MSC-SAVE-004] Tracked SaveGameMenu closed but no Saved event arrived in time. Trigger='{this.CurrentTriggerLabel}', GraceMs={(int)gracePeriod.TotalMilliseconds}, ElapsedSinceCloseMs={(int)elapsedSinceClose.TotalMilliseconds}, SaveFolder='{DiagnosticContext.CurrentSaveFolder}'. Common causes: save serialization failed, another mod aborted saving, or the menu was closed unexpectedly.",
            LogLevel.Warn
        );

        this.notifier.Warn("error.save-failed");

        if (this.currentCheckpointIsAutomatic)
            this.ScheduleAutomaticBackupRetry("vanilla save failed");

        this.Reset();
        return true;
    }

    private bool IsCoolingDown()
    {
        return DateTime.UtcNow - this.lastStartedUtc < this.getConfig().ButtonCooldown;
    }

    private void ScheduleAutomaticBackupRetry(string reason)
    {
        if (!this.getConfig().EnableAutomaticBackups)
            return;

        this.nextAutomaticBackupUtc = DateTime.UtcNow + TimeSpan.FromSeconds(AutomaticBackupRetrySeconds);
        this.monitor.Log(
            $"[MSC-AUTO-003] Automatic backup will retry later. RetrySeconds={AutomaticBackupRetrySeconds}, Reason='{reason}', NextAutomaticBackupUtc='{this.nextAutomaticBackupUtc:O}'.",
            LogLevel.Trace
        );
    }

    private void SetState(CheckpointState newState)
    {
        CheckpointState oldState = this.state;
        this.state = newState;
        this.stateStartedUtc = DateTime.UtcNow;

        if (oldState != newState)
            this.monitor.Log($"[MSC-STATE-001] State changed: {oldState} -> {newState}.", LogLevel.Trace);
    }
}
