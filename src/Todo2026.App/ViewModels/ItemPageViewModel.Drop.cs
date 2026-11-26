using Todo2026.App.Services.Drops;

namespace Todo2026.App.ViewModels;

// Skeleton.
public sealed partial class ItemPageViewModel
{
    public DropCheck CheckDrop(System.Windows.IDataObject data) => IsReadOnly ? DropCheck.Nothing : DropCheck.Nothing;

    public Task DropAsync(System.Windows.IDataObject data) => IsReadOnly ? Task.CompletedTask : Task.CompletedTask;
}
