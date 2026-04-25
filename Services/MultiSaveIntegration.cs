using System.Reflection;
using MultiSaveCheckpoint.Infrastructure;
using StardewModdingAPI;

namespace MultiSaveCheckpoint.Services;

internal sealed class MultiSaveIntegration
{
    private readonly IModRegistry modRegistry;
    private readonly IMonitor monitor;

    private MethodInfo? backupMethod;

    public MultiSaveIntegration(IModRegistry modRegistry, IMonitor monitor)
    {
        this.modRegistry = modRegistry;
        this.monitor = monitor;
    }

    public bool IsLoaded => this.modRegistry.Get(ModConstants.MultiSaveUniqueId) is not null;
    public bool HasBackupHook => this.backupMethod is not null;

    public void Resolve()
    {
        Type? multiSaveType = AppDomain.CurrentDomain
            .GetAssemblies()
            .Select(assembly => assembly.GetType(ModConstants.MultiSaveTypeName, throwOnError: false))
            .FirstOrDefault(type => type is not null);

        this.backupMethod = multiSaveType?.GetMethod("SaveBackup", BindingFlags.NonPublic | BindingFlags.Static);
    }

    public void CreateBackup()
    {
        if (this.backupMethod is null)
            throw new InvalidOperationException("Multi Save - Continued backup method has not been resolved.");

        this.monitor.Log(
            $"[MSC-MS-005] Invoking Multi Save backup hook. DeclaringType='{this.backupMethod.DeclaringType?.FullName}', Method='{this.backupMethod.Name}'.",
            LogLevel.Trace
        );

        this.backupMethod.Invoke(obj: null, parameters: Array.Empty<object>());
    }

    public void LogDiagnostics()
    {
        this.monitor.Log($"[MSC-INIT-004] Multi Save - Continued detected: {this.IsLoaded} (mod id: {ModConstants.MultiSaveUniqueId})", LogLevel.Trace);
        this.monitor.Log($"[MSC-INIT-005] Multi Save backup hook resolved: {this.HasBackupHook}", LogLevel.Trace);
    }
}
