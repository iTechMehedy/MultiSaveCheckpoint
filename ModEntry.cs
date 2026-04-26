using MultiSaveCheckpoint.Infrastructure;
using MultiSaveCheckpoint.Services;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace MultiSaveCheckpoint;

public sealed class ModEntry : Mod
{
    private ModConfig config = null!;
    private CheckpointWorkflow checkpoint = null!;
    private GmcmRegistrar gmcm = null!;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.config.Normalize();
        helper.WriteConfig(this.config);

        PlayerNotifier notifier = new(
            shouldShowMessages: () => this.config.ShowHudMessages,
            translate: this.Translate
        );

        CheckpointStartGuard guard = new(helper, this.Monitor, getConfig: () => this.config);
        MultiSaveIntegration multiSave = new(helper.ModRegistry, this.Monitor);
        SaveMenuLauncher saveMenu = new(this.Monitor);
        SaveSessionTracker saveSessionTracker = new(this.Monitor);

        this.checkpoint = new CheckpointWorkflow(
            monitor: this.Monitor,
            notifier: notifier,
            guard: guard,
            multiSave: multiSave,
            saveMenu: saveMenu,
            saveSessionTracker: saveSessionTracker,
            getConfig: () => this.config
        );

        this.gmcm = new GmcmRegistrar(
            helper: helper,
            manifest: this.ModManifest,
            getConfig: () => this.config,
            setConfig: value => this.config = value,
            translate: this.Translate
        );

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += this.OnSaveLoaded;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        helper.Events.GameLoop.Saved += this.OnSaved;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.checkpoint.ResolveExternalHooks();
        this.gmcm.Register();

        bool gmcmLoaded = this.Helper.ModRegistry.Get(ModConstants.GmcmUniqueId) is not null;
        this.checkpoint.LogStartupDetails(this.ModManifest.Name, this.ModManifest.Version.ToString(), gmcmLoaded);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        this.checkpoint.ResolveExternalHooks();
        this.checkpoint.Reset();
        this.checkpoint.ResetAutomaticBackupTimer();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.checkpoint.Reset();
        this.checkpoint.ClearAutomaticBackupTimer();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        this.checkpoint.Update();
    }

    private void OnSaved(object? sender, SavedEventArgs e)
    {
        this.checkpoint.OnVanillaSaveCompleted();
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !this.config.SaveKey.JustPressed())
            return;

        if (!this.config.EnableMod)
        {
            this.Monitor.Log("[MSC-PRE-013] Checkpoint hotkey ignored because the mod is disabled in config.", LogLevel.Trace);
            return;
        }

        this.Helper.Input.SuppressActiveKeybinds(this.config.SaveKey);
        this.checkpoint.TryStart();
    }

    private string Translate(string key)
    {
        return this.Helper.Translation.Get(key);
    }
}
