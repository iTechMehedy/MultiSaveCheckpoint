using System.Reflection;
using MultiSaveCheckpoint.Infrastructure;
using MultiSaveCheckpoint.Models;
using MultiSaveCheckpoint.Services;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace MultiSaveCheckpoint;

public sealed class ModEntry : Mod
{
    private ModConfig config = null!;
    private PlayerNotifier notifier = null!;
    private CheckpointGuard guard = null!;
    private GmcmRegistrar gmcm = null!;
    private MultiSaveIntegration multiSave = null!;
    private SaveMenuLauncher saveMenu = null!;

    private CheckpointState state = CheckpointState.Idle;
    private DateTime stateChangedUtc = DateTime.MinValue;
    private DateTime lastButtonPressedUtc = DateTime.MinValue;
    private int saveMenuClosedTicks;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();

        this.notifier = new PlayerNotifier(
            shouldShowMessages: () => this.config.ShowHudMessages,
            translate: this.T
        );

        this.guard = new CheckpointGuard(helper, this.Monitor);
        this.multiSave = new MultiSaveIntegration(helper.ModRegistry, this.Monitor);
        this.saveMenu = new SaveMenuLauncher(this.Monitor);
        this.gmcm = new GmcmRegistrar(
            helper: helper,
            manifest: this.ModManifest,
            getConfig: () => this.config,
            setConfig: value => this.config = value,
            translate: this.T
        );

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.GameLoop.Saved += this.OnSaved;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.ResolveHooks();
        this.gmcm.Register();
        this.LogStartupDetails();
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.ResolveHooks();
        this.ResetState();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.ResetState();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (this.state == CheckpointState.Idle)
            return;

        if (this.CheckForFailedVanillaSave())
            return;

        if (DateTime.UtcNow - this.stateChangedUtc < ModConstants.SaveTimeout)
            return;

        this.Monitor.Log($"Checkpoint save timed out while in state '{this.state}'. Resetting internal state.", LogLevel.Warn);
        this.notifier.Error("error.timeout");
        this.ResetState();
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !this.config.SaveKey.JustPressed())
            return;

        this.Helper.Input.SuppressActiveKeybinds(this.config.SaveKey);

        if (this.IsButtonCoolingDown())
            return;

        this.lastButtonPressedUtc = DateTime.UtcNow;
        this.StartCheckpointSave();
    }

    private void OnSaved(object? sender, SavedEventArgs e)
    {
        if (this.state != CheckpointState.WaitingForVanillaSave)
            return;

        this.CreateMultiSaveBackup();
    }

    private void StartCheckpointSave()
    {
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

        this.ResolveHooks();

        if (!this.ValidateDependencies())
            return;

        try
        {
            this.SetState(CheckpointState.OpeningSaveMenu);
            this.saveMenu.Open();

            this.SetState(CheckpointState.WaitingForVanillaSave);
            this.saveMenuClosedTicks = 0;

            this.notifier.Info("message.saving");
            this.Monitor.Log("Opened the vanilla save menu for a checkpoint save.", LogLevel.Info);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Failed to open the vanilla save menu: {ex}", LogLevel.Error);
            this.notifier.Error("error.open-save-menu");
            this.ResetState();
        }
    }

    private bool ValidateDependencies()
    {
        if (!this.saveMenu.IsResolved)
        {
            this.Monitor.Log("Could not find StardewValley.Menus.SaveGameMenu. The game may have changed its save UI internals.", LogLevel.Error);
            this.notifier.Error("error.save-menu-not-found");
            return false;
        }

        if (!this.multiSave.IsLoaded)
        {
            this.Monitor.Log("Required dependency recon88.MultiSave is not loaded.", LogLevel.Error);
            this.notifier.Error("error.multisave-not-loaded");
            return false;
        }

        if (!this.multiSave.HasBackupHook)
        {
            this.Monitor.Log("Could not find Multi Save - Continued's internal backup method. Make sure the installed version is supported.", LogLevel.Error);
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
            this.Monitor.Log("Vanilla save finished. Asking Multi Save - Continued to create a backup save point.", LogLevel.Info);

            if (!this.multiSave.TryCreateBackup())
            {
                this.notifier.Error("error.multisave-backup");
                return;
            }

            this.notifier.Info("message.created");
        }
        catch (TargetInvocationException ex)
        {
            Exception root = ex.InnerException ?? ex;
            this.Monitor.Log($"Checkpoint backup failed: {root}", LogLevel.Error);
            this.notifier.Error("error.multisave-backup");
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Checkpoint backup failed: {ex}", LogLevel.Error);
            this.notifier.Error("error.multisave-backup");
        }
        finally
        {
            this.ResetState();
        }
    }

    private bool CheckForFailedVanillaSave()
    {
        if (this.state != CheckpointState.WaitingForVanillaSave)
            return false;

        if (Game1.activeClickableMenu is not null)
        {
            this.saveMenuClosedTicks = 0;
            return false;
        }

        this.saveMenuClosedTicks++;
        if (this.saveMenuClosedTicks <= ModConstants.SaveFailureGraceTicks)
            return false;

        this.Monitor.Log(
            "Vanilla save menu closed and the Saved event did not fire within the grace period. " +
            "The checkpoint save likely failed because another mod blocked serialization.",
            LogLevel.Warn
        );

        this.notifier.Error("error.save-failed");
        this.ResetState();
        return true;
    }

    private bool IsButtonCoolingDown()
    {
        return DateTime.UtcNow - this.lastButtonPressedUtc < ModConstants.ButtonCooldown;
    }

    private void ResolveHooks()
    {
        this.saveMenu.Resolve();
        this.multiSave.Resolve();
    }

    private void LogStartupDetails()
    {
        bool gmcmLoaded = this.Helper.ModRegistry.Get(ModConstants.GmcmUniqueId) is not null;
        string? incompatibleModName = this.guard.GetKnownIncompatibleLoadedModName();

        this.Monitor.Log($"{this.ModManifest.Name} {this.ModManifest.Version} loaded.", LogLevel.Info);
        this.Monitor.Log($"GMCM detected: {gmcmLoaded}", LogLevel.Trace);
        this.saveMenu.LogDiagnostics();
        this.multiSave.LogDiagnostics();

        if (incompatibleModName is null)
            return;

        this.Monitor.Log(
            $"Known incompatible mod detected for mid-day checkpoint saving: {incompatibleModName}. Checkpoint hotkey will be blocked while it is installed.",
            LogLevel.Warn
        );
    }

    private string T(string key)
    {
        return this.Helper.Translation.Get(key);
    }

    private void SetState(CheckpointState newState)
    {
        this.state = newState;
        this.stateChangedUtc = DateTime.UtcNow;

        if (newState != CheckpointState.WaitingForVanillaSave)
            this.saveMenuClosedTicks = 0;
    }

    private void ResetState()
    {
        this.SetState(CheckpointState.Idle);
    }
}
