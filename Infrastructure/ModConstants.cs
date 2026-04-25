namespace MultiSaveCheckpoint.Infrastructure;

internal static class ModConstants
{
    public const string MultiSaveUniqueId = "recon88.MultiSave";
    public const string MultiSaveTypeName = "MultiSave.ModEntry";
    public const string SaveMenuTypeName = "StardewValley.Menus.SaveGameMenu";
    public const string GmcmUniqueId = "spacechase0.GenericModConfigMenu";
    public const string UnlockableBundlesUniqueId = "furyx639.UnlockableBundles";

    public static readonly TimeSpan ButtonCooldown = TimeSpan.FromSeconds(1.5);
    public static readonly TimeSpan SaveTimeout = TimeSpan.FromSeconds(20);
    public static readonly TimeSpan SaveCompletionGracePeriod = TimeSpan.FromMilliseconds(900);
}
