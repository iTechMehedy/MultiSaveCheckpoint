using System;
using System.Linq;
using System.Reflection;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace MultiSaveCheckpoint;

public sealed class ModEntry : Mod
{
    private const string MultiSaveUniqueId = "recon88.MultiSave";
    private const string MultiSaveTypeName = "MultiSave.ModEntry";
    private const string SaveMenuTypeName = "StardewValley.Menus.SaveGameMenu";
    private const string GmcmUniqueId = "spacechase0.GenericModConfigMenu";

    private ModConfig config = null!;
    private MethodInfo? multiSaveBackupMethod;
    private Type? saveMenuType;
    private bool saveRequested;
    private bool waitingForVanillaSave;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.GameLoop.Saved += this.OnSaved;
        helper.Events.GameLoop.ReturnedToTitle += this.OnReturnedToTitle;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.RegisterWithGmcm();
        this.ResolveHooks();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        this.saveRequested = false;
        this.waitingForVanillaSave = false;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsWorldReady || !this.config.SaveKey.JustPressed())
            return;

        this.Helper.Input.SuppressActiveKeybinds(this.config.SaveKey);

        if (!Context.IsMainPlayer)
        {
            this.WarnPlayer("Only the host can create a checkpoint save.");
            return;
        }

        if (this.saveRequested || this.waitingForVanillaSave)
        {
            this.WarnPlayer("A checkpoint save is already running.");
            return;
        }

        if (Game1.activeClickableMenu is not null)
        {
            this.WarnPlayer("Close menus before creating a checkpoint save.");
            return;
        }

        if (Game1.eventUp || Game1.CurrentEvent is not null)
        {
            this.WarnPlayer("Checkpoint saving is blocked during events.");
            return;
        }

        this.ResolveHooks();
        if (this.saveMenuType is null)
        {
            this.Monitor.Log("Could not find StardewValley.Menus.SaveGameMenu. The game may have changed its save UI internals.", LogLevel.Error);
            this.WarnPlayer("Checkpoint save failed: save menu not found.");
            return;
        }

        if (this.multiSaveBackupMethod is null)
        {
            this.Monitor.Log("Could not find Multi Save's internal backup method. Make sure Multi Save - Continued is installed and up to date.", LogLevel.Error);
            this.WarnPlayer("Checkpoint save failed: Multi Save hook not found.");
            return;
        }

        try
        {
            object? saveMenu = Activator.CreateInstance(this.saveMenuType, nonPublic: true);
            if (saveMenu is null)
                throw new InvalidOperationException("SaveGameMenu instance was null.");

            this.saveRequested = true;
            this.waitingForVanillaSave = true;
            Game1.activeClickableMenu = (StardewValley.Menus.IClickableMenu)saveMenu;

            this.ShowPlayer("Saving checkpoint...");
            this.Monitor.Log("Opened the vanilla save menu for a checkpoint save.", LogLevel.Info);
        }
        catch (Exception ex)
        {
            this.saveRequested = false;
            this.waitingForVanillaSave = false;
            this.Monitor.Log($"Failed to open the vanilla save menu: {ex}", LogLevel.Error);
            this.WarnPlayer("Checkpoint save failed. Check the SMAPI log.");
        }
    }

    private void OnSaved(object? sender, SavedEventArgs e)
    {
        if (!this.saveRequested)
            return;

        try
        {
            this.waitingForVanillaSave = false;
            this.Monitor.Log("Vanilla save finished. Asking Multi Save - Continued to create a backup save point.", LogLevel.Info);
            this.multiSaveBackupMethod?.Invoke(obj: null, parameters: Array.Empty<object>());
            this.ShowPlayer("Checkpoint save created.");
        }
        catch (TargetInvocationException ex)
        {
            Exception root = ex.InnerException ?? ex;
            this.Monitor.Log($"Checkpoint backup failed: {root}", LogLevel.Error);
            this.WarnPlayer("Checkpoint save finished, but the Multi Save backup failed.");
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"Checkpoint backup failed: {ex}", LogLevel.Error);
            this.WarnPlayer("Checkpoint save finished, but the Multi Save backup failed.");
        }
        finally
        {
            this.saveRequested = false;
            this.waitingForVanillaSave = false;
        }
    }

    private void ResolveHooks()
    {
        this.saveMenuType = typeof(Game1).Assembly.GetType(SaveMenuTypeName, throwOnError: false);

        Type? multiSaveType = AppDomain.CurrentDomain
            .GetAssemblies()
            .Select(assembly => assembly.GetType(MultiSaveTypeName, throwOnError: false))
            .FirstOrDefault(type => type is not null);

        this.multiSaveBackupMethod = multiSaveType?.GetMethod("SaveBackup", BindingFlags.NonPublic | BindingFlags.Static);

        if (this.Helper.ModRegistry.Get(MultiSaveUniqueId) is null)
            this.Monitor.Log("Required dependency recon88.MultiSave is not loaded.", LogLevel.Warn);
    }

    private void RegisterWithGmcm()
    {
        IGenericModConfigMenuApi? gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(GmcmUniqueId);
        if (gmcm is null)
            return;

        gmcm.Register(
            mod: this.ModManifest,
            reset: () => this.config = new ModConfig(),
            save: () => this.Helper.WriteConfig(this.config)
        );

        gmcm.AddSectionTitle(
            this.ModManifest,
            () => "Checkpoint save"
        );

        gmcm.AddParagraph(
            this.ModManifest,
            () => "This mod opens the game's normal save screen, then tells Multi Save - Continued to create a backup save point after the save finishes."
        );

        gmcm.AddKeybindList(
            this.ModManifest,
            getValue: () => this.config.SaveKey,
            setValue: value => this.config.SaveKey = value,
            name: () => "Checkpoint save key",
            tooltip: () => "Press this key in-game to create a checkpoint save and then a Multi Save backup."
        );

        gmcm.AddBoolOption(
            this.ModManifest,
            getValue: () => this.config.ShowHudMessages,
            setValue: value => this.config.ShowHudMessages = value,
            name: () => "Show HUD messages",
            tooltip: () => "Show short in-game messages when a checkpoint save starts, succeeds, or fails."
        );
    }

    private void ShowPlayer(string message)
    {
        if (this.config.ShowHudMessages)
            Game1.addHUDMessage(new HUDMessage(message, HUDMessage.newQuest_type));
    }

    private void WarnPlayer(string message)
    {
        if (this.config.ShowHudMessages)
            Game1.addHUDMessage(new HUDMessage(message, HUDMessage.error_type));
    }
}
