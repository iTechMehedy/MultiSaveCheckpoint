using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace MultiSaveCheckpoint;

internal sealed class ModConfig
{
    public const int MinButtonCooldownMilliseconds = 250;
    public const int MaxButtonCooldownMilliseconds = 10000;
    public const int MinSaveTimeoutSeconds = 5;
    public const int MaxSaveTimeoutSeconds = 120;
    public const int MinSaveCompletionGraceMilliseconds = 250;
    public const int MaxSaveCompletionGraceMilliseconds = 10000;
    public const int MinAutomaticBackupIntervalMinutes = 2;
    public const int MaxAutomaticBackupIntervalMinutes = 15;

    public bool EnableMod { get; set; } = true;
    public KeybindList SaveKey { get; set; } = new(SButton.F6);
    public bool ShowHudMessages { get; set; } = true;

    public bool EnableAutomaticBackups { get; set; } = false;
    public int AutomaticBackupIntervalMinutes { get; set; } = 5;

    public bool BlockKnownIncompatibleMods { get; set; } = true;
    public bool BlockKnownIncompatibleRuntimeObjects { get; set; } = true;

    public int ButtonCooldownMilliseconds { get; set; } = 1500;
    public int SaveTimeoutSeconds { get; set; } = 20;
    public int SaveCompletionGraceMilliseconds { get; set; } = 900;

    public TimeSpan ButtonCooldown => TimeSpan.FromMilliseconds(this.ButtonCooldownMilliseconds);
    public TimeSpan SaveTimeout => TimeSpan.FromSeconds(this.SaveTimeoutSeconds);
    public TimeSpan SaveCompletionGracePeriod => TimeSpan.FromMilliseconds(this.SaveCompletionGraceMilliseconds);
    public TimeSpan AutomaticBackupInterval => TimeSpan.FromMinutes(this.AutomaticBackupIntervalMinutes);

    public void Normalize()
    {
        if (this.SaveKey is null)
            this.SaveKey = new KeybindList(SButton.F6);

        this.ButtonCooldownMilliseconds = Clamp(this.ButtonCooldownMilliseconds, MinButtonCooldownMilliseconds, MaxButtonCooldownMilliseconds);
        this.SaveTimeoutSeconds = Clamp(this.SaveTimeoutSeconds, MinSaveTimeoutSeconds, MaxSaveTimeoutSeconds);
        this.SaveCompletionGraceMilliseconds = Clamp(this.SaveCompletionGraceMilliseconds, MinSaveCompletionGraceMilliseconds, MaxSaveCompletionGraceMilliseconds);
        this.AutomaticBackupIntervalMinutes = Clamp(this.AutomaticBackupIntervalMinutes, MinAutomaticBackupIntervalMinutes, MaxAutomaticBackupIntervalMinutes);
    }

    private static int Clamp(int value, int min, int max)
    {
        return Math.Min(Math.Max(value, min), max);
    }
}
