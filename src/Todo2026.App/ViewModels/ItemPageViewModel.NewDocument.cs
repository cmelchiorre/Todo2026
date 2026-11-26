using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels;

// RED skeleton: "New document" (Create FILE and add LINK) does nothing yet.
public sealed partial class ItemPageViewModel
{
    private readonly List<string> _createdFiles = [];

    public IReadOnlyList<string> CreatedFiles => _createdFiles;

    [RelayCommand(CanExecute = nameof(CanModifyLinks))]
    private Task NewDocumentAsync()
    {
        FlushTextEdit();
        return Task.CompletedTask;
    }
}
