using MultiSaveCheckpoint.Infrastructure;
using StardewModdingAPI;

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
            reset: () => this.setConfig(new ModConfig()),
            save: () => this.helper.WriteConfig(this.getConfig())
        );

        gmcm.AddSectionTitle(this.manifest, () => this.T("gmcm.section-title"));
        gmcm.AddParagraph(this.manifest, () => this.T("gmcm.paragraph"));

        gmcm.AddKeybindList(
            mod: this.manifest,
            getValue: () => this.getConfig().SaveKey,
            setValue: value => this.getConfig().SaveKey = value,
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
    }

    private string T(string key)
    {
        return this.translate(key);
    }
}
