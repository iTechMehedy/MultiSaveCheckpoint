using StardewValley.Menus;

namespace MultiSaveCheckpoint.Models;

internal sealed class SaveSession
{
    public SaveSession(IClickableMenu menuInstance, DateTime startedUtc)
    {
        this.MenuInstance = menuInstance;
        this.StartedUtc = startedUtc;
        this.MenuObservedOpenUtc = startedUtc;
    }

    public IClickableMenu MenuInstance { get; }
    public DateTime StartedUtc { get; }
    public DateTime MenuObservedOpenUtc { get; }
    public DateTime? MenuClosedUtc { get; private set; }
    public DateTime? SavedEventUtc { get; private set; }

    public bool HasClosed => this.MenuClosedUtc is not null;
    public bool HasSavedEvent => this.SavedEventUtc is not null;
    public bool IsReadyToFinalize => this.HasClosed && this.HasSavedEvent;

    public void MarkClosed(DateTime utcNow)
    {
        this.MenuClosedUtc ??= utcNow;
    }

    public void MarkSaved(DateTime utcNow)
    {
        this.SavedEventUtc ??= utcNow;
    }
}
