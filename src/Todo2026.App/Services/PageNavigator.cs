namespace Todo2026.App.Services;

// Page view models ask the DASHBOARD to open or close the ITEM PAGE through this singleton (no reference to the DASHBOARD).
public sealed class PageNavigator
{
    public event EventHandler<Guid>? ItemOpenRequested;

    public event EventHandler? ItemCloseRequested;

    public void OpenItem(Guid itemId) => ItemOpenRequested?.Invoke(this, itemId);

    public void CloseItem() => ItemCloseRequested?.Invoke(this, EventArgs.Empty);
}
