using StardewValley;

namespace MultiSaveCheckpoint.Services;

internal sealed class PlayerNotifier
{
    private readonly Func<bool> shouldShowMessages;
    private readonly Func<string, string> translate;

    public PlayerNotifier(Func<bool> shouldShowMessages, Func<string, string> translate)
    {
        this.shouldShowMessages = shouldShowMessages;
        this.translate = translate;
    }

    public void Info(string translationKey)
    {
        this.Show(translationKey, HUDMessage.newQuest_type);
    }

    public void Warn(string translationKey)
    {
        this.Show(translationKey, HUDMessage.error_type);
    }

    public void Error(string translationKey)
    {
        this.Warn(translationKey);
    }

    private void Show(string translationKey, int messageType)
    {
        if (!this.shouldShowMessages())
            return;

        Game1.addHUDMessage(new HUDMessage(this.translate(translationKey), messageType));
    }
}
