using System.Reflection;
using MultiSaveCheckpoint.Infrastructure;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace MultiSaveCheckpoint.Services;

internal sealed class SaveMenuLauncher
{
    private readonly IMonitor monitor;

    private Type? saveMenuType;
    private ConstructorInfo? saveMenuConstructor;

    public SaveMenuLauncher(IMonitor monitor)
    {
        this.monitor = monitor;
    }

    public bool IsResolved => this.saveMenuConstructor is not null;

    public void Resolve()
    {
        this.saveMenuType = typeof(Game1).Assembly.GetType(ModConstants.SaveMenuTypeName, throwOnError: false);
        this.saveMenuConstructor = this.saveMenuType?.GetConstructor(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            types: Type.EmptyTypes,
            modifiers: null
        );
    }

    public IClickableMenu Open()
    {
        if (this.saveMenuType is null || this.saveMenuConstructor is null)
            throw new InvalidOperationException("SaveGameMenu type/constructor has not been resolved.");

        this.monitor.Log(
            $"[MSC-SAVE-006] Creating vanilla save menu instance. Type='{this.saveMenuType.FullName}', Constructor='{this.saveMenuConstructor}'.",
            LogLevel.Trace
        );

        object? menu = this.saveMenuConstructor.Invoke(parameters: null);
        if (menu is not IClickableMenu clickableMenu)
            throw new InvalidOperationException("SaveGameMenu instance could not be created as an IClickableMenu.");

        Game1.activeClickableMenu = clickableMenu;
        return clickableMenu;
    }

    public void LogDiagnostics()
    {
        this.monitor.Log(
            $"[MSC-INIT-003] Save menu resolved: {this.IsResolved} (type: {ModConstants.SaveMenuTypeName}, constructors: {this.DescribeConstructors()})",
            this.IsResolved ? LogLevel.Trace : LogLevel.Warn
        );
    }

    private string DescribeConstructors()
    {
        if (this.saveMenuType is null)
            return "<type not found>";

        ConstructorInfo[] constructors = this.saveMenuType.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (constructors.Length == 0)
            return "<none>";

        return string.Join(" | ", constructors.Select(constructor => constructor.ToString()));
    }
}
