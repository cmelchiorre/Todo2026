using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;

namespace Todo2026.App.ViewModels.Dialogs;

// What the USER confirmed in the export dialog: the inclusive range and the format. A null dialog result means Cancel (3a).
public sealed record ExportRequest(DateOnly From, DateOnly To, ArchiveExportFormat Format);

// The export dialog of Export ARCHIVE (step 2, alternate flow 2a, D-20): From and To pre-filled with the oldest and the newest
// ArchivedDate, the format (JSON by default), and the number of ARCHIVED ITEMs in the range, re-counted as a date changes.
// Export is disabled while the range holds no ITEM (2a) or From is later than To (then a hint says why, on the peach pill of the
// §1.11 required-field pattern). The values are the dialog's own: only Export returns them, Cancel changes nothing (3a).
public sealed partial class ExportDialogViewModel : DialogViewModel<ExportRequest>
{
    private readonly Func<DateOnly, DateOnly, int> _countInRange;

    // False while the constructor sets the two dates: the range is counted once, when both are known.
    private readonly bool _initialized;

    public ExportDialogViewModel(
        DateOnly oldest, DateOnly newest, Func<DateOnly, DateOnly, int> countInRange, ExportRequest? previous = null)
    {
        ArgumentNullException.ThrowIfNull(countInRange);
        _countInRange = countInRange;
        FromDate = oldest;
        ToDate = newest;
        _initialized = true;
        Recount();
    }

    public string Heading { get; } = "Export archive";

    public string JsonLabel { get; } = "JSON - all data, structured";

    public string DocxLabel { get; } = "DOCX - a document to read";

    public string RangeHint { get; } = "The start date must not be later than the end date.";

    public bool IsBusy { get; init; }

    public string StatusText => CountText;

    public bool IsEditable => !IsCompleted;

    public void Finish() => _ = IsBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FromText), nameof(FromSelection), nameof(IsRangeInvalid), nameof(IsRangeHintVisible))]
    public partial DateOnly FromDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToText), nameof(ToSelection), nameof(IsRangeInvalid), nameof(IsRangeHintVisible))]
    public partial DateOnly ToDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsJson), nameof(IsDocx))]
    public partial ArchiveExportFormat Format { get; set; }

    // The number of ARCHIVED ITEMs in the range, as of the last date change (0 for an impossible range).
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial int Count { get; private set; }

    // The date fields show the short date of the USER's culture (DateText); the file name uses ISO dates (ArchiveExporter).
    public string FromText => DateText.Format(FromDate);

    public string ToText => DateText.Format(ToDate);

    // The selection the calendar popup of each field opens on.
    public DateTime FromSelection => FromDate.ToDateTime(TimeOnly.MinValue);

    public DateTime ToSelection => ToDate.ToDateTime(TimeOnly.MinValue);

    // "<n> ITEM(s) in this range", or the empty-range text of 2a.
    public string CountText => Count > 0
        ? Count.ToString(CultureInfo.CurrentCulture) + " ITEM(s) in this range"
        : "No items in this range.";

    public bool IsRangeInvalid => FromDate > ToDate;

    public bool IsRangeHintVisible => IsRangeInvalid;

    // The two radio buttons of the format write one Format. Unchecking a button decides nothing: checking the other one does.
    public bool IsJson
    {
        get => Format == ArchiveExportFormat.Json;
        set
        {
            if (value)
            {
                Format = ArchiveExportFormat.Json;
            }
        }
    }

    public bool IsDocx
    {
        get => Format == ArchiveExportFormat.Docx;
        set
        {
            if (value)
            {
                Format = ArchiveExportFormat.Docx;
            }
        }
    }

    partial void OnFromDateChanged(DateOnly value) => Recount();

    partial void OnToDateChanged(DateOnly value) => Recount();

    // The count is read once per date change, never per binding read. An impossible range counts nothing and reads nothing.
    private void Recount()
    {
        if (!_initialized)
        {
            return;
        }

        Count = IsRangeInvalid ? 0 : _countInRange(FromDate, ToDate);
        ConfirmCommand.NotifyCanExecuteChanged();
    }

    // The calendar popups report a day through these (DateSelectorView.PickCommand takes a DateOnly).
    [RelayCommand]
    private void PickFrom(DateOnly date) => FromDate = date;

    [RelayCommand]
    private void PickTo(DateOnly date) => ToDate = date;

    private bool CanConfirm() => !IsRangeInvalid && Count > 0;

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        if (CanConfirm())
        {
            Complete(new ExportRequest(FromDate, ToDate, Format));
        }
    }
}
