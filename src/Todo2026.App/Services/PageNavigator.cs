namespace Todo2026.App.Services;

// The two modes of the one ITEM PAGE (D-09): editable from the BACKLOG, for viewing only from the ARCHIVE.
public enum ItemPageMode
{
    Editable,
    Viewing,
}

// Page view models ask the DASHBOARD to open or close the ITEM PAGE through this singleton (no reference to the DASHBOARD).
public sealed class PageNavigator
{
    public event EventHandler<Guid>? ItemOpenRequested;

    // Open ITEM for Viewing (ARCH-02): the ARCHIVE asks for the ITEM PAGE in Viewing mode.
    public event EventHandler<Guid>? ItemViewRequested;

    public event EventHandler? ItemCloseRequested;

    // Create New ITEM: the BACKLOG asks for the ITEM PAGE on a new, not yet saved ITEM.
    public event EventHandler? NewItemRequested;

    public void NewItem() => NewItemRequested?.Invoke(this, EventArgs.Empty);

    public void OpenItem(Guid itemId) => ItemOpenRequested?.Invoke(this, itemId);

    public void ViewItem(Guid itemId) => ItemViewRequested?.Invoke(this, itemId);

    public void CloseItem() => ItemCloseRequested?.Invoke(this, EventArgs.Empty);
}
