using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace MultiSaveCheckpoint;

internal sealed class ModConfig
{
    public bool EnableMod { get; set; } = true;
    public KeybindList SaveKey { get; set; } = new(SButton.F6);
    public bool ShowHudMessages { get; set; } = true;

    public bool BlockKnownIncompatibleMods { get; set; } = true;
    public bool BlockKnownIncompatibleRuntimeObjects { get; set; } = true;

    public int ButtonCooldownMilliseconds { get; set; } = 1500;
    public int SaveTimeoutSeconds { get; set; } = 20;
    public int SaveCompletionGraceMilliseconds { get; set; } = 900;

    public TimeSpan ButtonCooldown => TimeSpan.FromMilliseconds(Clamp(this.ButtonCooldownMilliseconds, 250, 10000));
    public TimeSpan SaveTimeout => TimeSpan.FromSeconds(Clamp(this.SaveTimeoutSeconds, 5, 120));
    public TimeSpan SaveCompletionGracePeriod => TimeSpan.FromMilliseconds(Clamp(this.SaveCompletionGraceMilliseconds, 250, 10000));

    private static int Clamp(int value, int min, int max)
    {
        return Math.Min(Math.Max(value, min), max);
    }
}
