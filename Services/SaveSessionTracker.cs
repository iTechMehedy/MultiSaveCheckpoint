using MultiSaveCheckpoint.Infrastructure;
using MultiSaveCheckpoint.Models;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace MultiSaveCheckpoint.Services;

internal sealed class SaveSessionTracker
{
    private readonly IMonitor monitor;
    private SaveSession? currentSession;

    public SaveSessionTracker(IMonitor monitor)
    {
        this.monitor = monitor;
    }

    public SaveSession? CurrentSession => this.currentSession;
    public bool HasActiveSession => this.currentSession is not null;
    public bool IsReadyToFinalize => this.currentSession?.IsReadyToFinalize == true;

    public void Start(IClickableMenu menuInstance)
    {
        this.currentSession = new SaveSession(menuInstance, DateTime.UtcNow);
    }

    public void Reset()
    {
        this.currentSession = null;
    }

    public bool MarkSaved(DateTime utcNow, out bool menuClosed)
    {
        menuClosed = false;

        if (this.currentSession is null)
            return false;

        this.currentSession.MarkSaved(utcNow);
        menuClosed = this.currentSession.HasClosed;
        return true;
    }

    public void UpdateMenuLifecycle()
    {
        if (this.currentSession is null)
            return;

        if (ReferenceEquals(Game1.activeClickableMenu, this.currentSession.MenuInstance))
            return;

        if (this.currentSession.HasClosed)
            return;

        this.currentSession.MarkClosed(DateTime.UtcNow);
        string activeMenuType = Game1.activeClickableMenu?.GetType().FullName ?? "<none>";
        this.monitor.Log(
            $"[MSC-SAVE-008] Tracked save menu closed. Waiting for Saved event grace window. SaveFolder='{DiagnosticContext.CurrentSaveFolder}', NextActiveMenu='{activeMenuType}'.",
            LogLevel.Trace
        );
    }

    public bool HasSaveFailed(TimeSpan gracePeriod, out TimeSpan elapsedSinceClose)
    {
        elapsedSinceClose = TimeSpan.Zero;

        if (this.currentSession is null || this.currentSession.HasSavedEvent || !this.currentSession.HasClosed)
            return false;

        elapsedSinceClose = DateTime.UtcNow - this.currentSession.MenuClosedUtc!.Value;
        return elapsedSinceClose >= gracePeriod;
    }
}
