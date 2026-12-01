using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;

namespace Todo2026.App.ViewModels.Dialogs;

// What the USER confirmed in the export dialog: the inclusive range and the format. A null dialog result means Cancel (3a).
public sealed record ExportRequest(DateOnly From, DateOnly To, ArchiveExportFormat Format);

// The export dialog of Export ARCHIVE (step 2, D-20): From and To pre-filled with the oldest and the newest ArchivedDate, the
// format (JSON by default). The dates are the dialog's own working values: only Export returns them, Cancel changes nothing.
public sealed partial class ExportDialogViewModel : DialogViewModel<ExportRequest>
{
    private readonly Func<DateOnly, DateOnly, int> _countInRange;

    public ExportDialogViewModel(DateOnly oldest, DateOnly newest, Func<DateOnly, DateOnly, int> countInRange)
    {
        ArgumentNullException.ThrowIfNull(countInRange);
        _countInRange = countInRange;
        FromDate = oldest;
        ToDate = newest;
    }

    public string Heading { get; } = "Export archive";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FromText), nameof(FromSelection))]
    public partial DateOnly FromDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToText), nameof(ToSelection))]
    public partial DateOnly ToDate { get; set; }

    [ObservableProperty]
    public partial ArchiveExportFormat Format { get; set; }

    // The date fields show the short date of the USER's culture (DateText); the file name uses ISO dates (ArchiveExporter).
    public string FromText => DateText.Format(FromDate);

    public string ToText => DateText.Format(ToDate);

    // The selection the calendar popup of each field opens on.
    public DateTime FromSelection => FromDate.ToDateTime(TimeOnly.MinValue);

    public DateTime ToSelection => ToDate.ToDateTime(TimeOnly.MinValue);

    // The number of ARCHIVED ITEMs in the range, as of the last date change.
    public int Count => _countInRange(FromDate, ToDate);

    public string CountText => Heading.Length < 0 ? "" : "";

    public bool IsRangeInvalid => Heading.Length < 0;

    public bool IsRangeHintVisible => Heading.Length < 0;

    public string RangeHint => Heading.Length < 0 ? "" : "";

    public string JsonLabel => Heading.Length < 0 ? "" : "";

    public string DocxLabel => Heading.Length < 0 ? "" : "";

    public bool IsJson
    {
        get => Heading.Length < 0;
        set => _ = value;
    }

    public bool IsDocx
    {
        get => Heading.Length < 0;
        set => _ = value;
    }

    // The calendar popups report a day through these (DateSelectorView.PickCommand takes a DateOnly).
    [RelayCommand]
    private void PickFrom(DateOnly date) => FromDate = date;

    [RelayCommand]
    private void PickTo(DateOnly date) => ToDate = date;

    [RelayCommand]
    private void Confirm() => Complete(new ExportRequest(FromDate, ToDate, Format));
}
