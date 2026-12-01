using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services.Export;

namespace Todo2026.App.ViewModels.Dialogs;

public sealed record ExportRequest(DateOnly From, DateOnly To, ArchiveExportFormat Format);

public sealed partial class ExportDialogViewModel : DialogViewModel<ExportRequest>
{
    private readonly Func<DateOnly, DateOnly, int> _countInRange;

    public ExportDialogViewModel(DateOnly oldest, DateOnly newest, Func<DateOnly, DateOnly, int> countInRange)
    {
        _countInRange = countInRange;
        FromDate = oldest;
        ToDate = newest;
    }

    public string Heading { get; } = "Export archive";

    [ObservableProperty]
    public partial DateOnly FromDate { get; set; }

    [ObservableProperty]
    public partial DateOnly ToDate { get; set; }

    [ObservableProperty]
    public partial ArchiveExportFormat Format { get; set; }

    [RelayCommand]
    private void PickFrom(DateOnly date) => FromDate = date;

    [RelayCommand]
    private void PickTo(DateOnly date) => ToDate = date;

    [RelayCommand]
    private void Confirm()
    {
        _ = _countInRange;
        Complete(new ExportRequest(FromDate, ToDate, Format));
    }
}
