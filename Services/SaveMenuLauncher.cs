using MultiSaveCheckpoint.Infrastructure;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace MultiSaveCheckpoint.Services;

internal sealed class SaveMenuLauncher
{
    private readonly IMonitor monitor;

    private Type? saveMenuType;

    public SaveMenuLauncher(IMonitor monitor)
    {
        this.monitor = monitor;
    }

    public bool IsResolved => this.saveMenuType is not null;

    public void Resolve()
    {
        this.saveMenuType = typeof(Game1).Assembly.GetType(ModConstants.SaveMenuTypeName, throwOnError: false);
    }

    public void Open()
    {
        if (this.saveMenuType is null)
            throw new InvalidOperationException("SaveGameMenu type has not been resolved.");

        object? menu = Activator.CreateInstance(this.saveMenuType, nonPublic: true);
        if (menu is not IClickableMenu clickableMenu)
            throw new InvalidOperationException("SaveGameMenu instance could not be created as an IClickableMenu.");

        Game1.activeClickableMenu = clickableMenu;
    }

    public void LogDiagnostics()
    {
        this.monitor.Log($"Save menu resolved: {this.IsResolved}", LogLevel.Trace);
    }
}
