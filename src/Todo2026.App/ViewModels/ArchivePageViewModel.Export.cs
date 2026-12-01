using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels;

public sealed partial class ArchivePageViewModel
{
    [RelayCommand]
    private Task ExportAsync() => _exporter is null ? Task.CompletedTask : Task.CompletedTask;
}
