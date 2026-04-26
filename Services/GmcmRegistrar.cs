using MultiSaveCheckpoint.Infrastructure;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace MultiSaveCheckpoint.Services;

internal sealed class GmcmRegistrar
{
    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly Func<ModConfig> getConfig;
    private readonly Action<ModConfig> setConfig;
    private readonly Func<string, string> translate;

    public GmcmRegistrar(
        IModHelper helper,
        IManifest manifest,
        Func<ModConfig> getConfig,
        Action<ModConfig> setConfig,
        Func<string, string> translate)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.getConfig = getConfig;
        this.setConfig = setConfig;
        this.translate = translate;
    }

    public void Register()
    {
        IGenericModConfigMenuApi? gmcm = this.helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(ModConstants.GmcmUniqueId);
        if (gmcm is null)
            return;

        gmcm.Register(
            mod: this.manifest,
            reset: this.ResetConfig,
            save: this.SaveConfig
        );

        gmcm.AddSectionTitle(this.manifest, () => this.T("gmcm.section-title"));
        gmcm.AddParagraph(this.manifest, () => this.T("gmcm.paragraph"));

        gmcm.AddBoolOption(
            mod: this.manifest,
            getValue: () => this.getConfig().EnableMod,
            setValue: value => this.getConfig().EnableMod = value,
            name: () => this.T("gmcm.option.enable-mod.name"),
            tooltip: () => this.T("gmcm.option.enable-mod.tooltip")
        );

        gmcm.AddKeybindList(
            mod: this.manifest,
            getValue: () => this.getConfig().SaveKey,
            setValue: value => this.getConfig().SaveKey = value ?? new KeybindList(SButton.F6),
            name: () => this.T("gmcm.option.save-key.name"),
            tooltip: () => this.T("gmcm.option.save-key.tooltip")
        );

        gmcm.AddBoolOption(
            mod: this.manifest,
            getValue: () => this.getConfig().ShowHudMessages,
            setValue: value => this.getConfig().ShowHudMessages = value,
            name: () => this.T("gmcm.option.show-hud.name"),
            tooltip: () => this.T("gmcm.option.show-hud.tooltip")
        );

        gmcm.AddSectionTitle(this.manifest, () => this.T("gmcm.auto-section-title"));

        gmcm.AddBoolOption(
            mod: this.manifest,
            getValue: () => this.getConfig().EnableAutomaticBackups,
            setValue: value => this.getConfig().EnableAutomaticBackups = value,
            name: () => this.T("gmcm.option.enable-auto-backups.name"),
            tooltip: () => this.T("gmcm.option.enable-auto-backups.tooltip")
        );

        gmcm.AddNumberOption(
            mod: this.manifest,
            getValue: () => this.getConfig().AutomaticBackupIntervalMinutes,
            setValue: value => this.getConfig().AutomaticBackupIntervalMinutes = value,
            name: () => this.T("gmcm.option.auto-backup-interval.name"),
            tooltip: () => this.T("gmcm.option.auto-backup-interval.tooltip"),
            min: ModConfig.MinAutomaticBackupIntervalMinutes,
            max: ModConfig.MaxAutomaticBackupIntervalMinutes,
            interval: 1,
            formatValue: value => $"{value} min"
        );

        gmcm.AddSectionTitle(this.manifest, () => this.T("gmcm.advanced-section-title"));

        gmcm.AddBoolOption(
            mod: this.manifest,
            getValue: () => this.getConfig().BlockKnownIncompatibleMods,
            setValue: value => this.getConfig().BlockKnownIncompatibleMods = value,
            name: () => this.T("gmcm.option.block-incompatible-mods.name"),
            tooltip: () => this.T("gmcm.option.block-incompatible-mods.tooltip")
        );

        gmcm.AddBoolOption(
            mod: this.manifest,
            getValue: () => this.getConfig().BlockKnownIncompatibleRuntimeObjects,
            setValue: value => this.getConfig().BlockKnownIncompatibleRuntimeObjects = value,
            name: () => this.T("gmcm.option.block-runtime-objects.name"),
            tooltip: () => this.T("gmcm.option.block-runtime-objects.tooltip")
        );

        gmcm.AddNumberOption(
            mod: this.manifest,
            getValue: () => this.getConfig().ButtonCooldownMilliseconds,
            setValue: value => this.getConfig().ButtonCooldownMilliseconds = value,
            name: () => this.T("gmcm.option.button-cooldown.name"),
            tooltip: () => this.T("gmcm.option.button-cooldown.tooltip"),
            min: ModConfig.MinButtonCooldownMilliseconds,
            max: ModConfig.MaxButtonCooldownMilliseconds,
            interval: 250,
            formatValue: value => $"{value} ms"
        );

        gmcm.AddNumberOption(
            mod: this.manifest,
            getValue: () => this.getConfig().SaveTimeoutSeconds,
            setValue: value => this.getConfig().SaveTimeoutSeconds = value,
            name: () => this.T("gmcm.option.save-timeout.name"),
            tooltip: () => this.T("gmcm.option.save-timeout.tooltip"),
            min: ModConfig.MinSaveTimeoutSeconds,
            max: ModConfig.MaxSaveTimeoutSeconds,
            interval: 5,
            formatValue: value => $"{value}s"
        );

        gmcm.AddNumberOption(
            mod: this.manifest,
            getValue: () => this.getConfig().SaveCompletionGraceMilliseconds,
            setValue: value => this.getConfig().SaveCompletionGraceMilliseconds = value,
            name: () => this.T("gmcm.option.save-grace.name"),
            tooltip: () => this.T("gmcm.option.save-grace.tooltip"),
            min: ModConfig.MinSaveCompletionGraceMilliseconds,
            max: ModConfig.MaxSaveCompletionGraceMilliseconds,
            interval: 250,
            formatValue: value => $"{value} ms"
        );
    }

    private void ResetConfig()
    {
        ModConfig config = new();
        config.Normalize();
        this.setConfig(config);
    }

    private void SaveConfig()
    {
        ModConfig config = this.getConfig();
        config.Normalize();
        this.helper.WriteConfig(config);
    }

    private string T(string key)
    {
        return this.translate(key);
    }
}
