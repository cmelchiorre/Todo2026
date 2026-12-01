using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;

namespace Todo2026.App.ViewModels.Dialogs;

// What the USER confirmed in the export dialog: the inclusive range, the format and whether the exported ITEMs are deleted from
// the system after the export (off by default; ARCH-07). A null dialog result means Cancel (3a).
public sealed record ExportRequest(DateOnly From, DateOnly To, ArchiveExportFormat Format, bool DeleteAfterExport = false);

// The export dialog of Export ARCHIVE (step 2, alternate flow 2a, D-20): From and To pre-filled with the oldest and the newest
// ArchivedDate, the format (JSON by default), and the number of ARCHIVED ITEMs in the range, re-counted as a date changes.
// Export is disabled while the range holds no ITEM (2a) or From is later than To (then a hint says why, on the peach pill of the
// §1.11 required-field pattern). The values are the dialog's own: only Export returns them, Cancel changes nothing (3a).
public sealed partial class ExportDialogViewModel : DialogViewModel<ExportRequest>
{
    // The Cancel of the busy state: never executable (BusyDialogViewModel does the same).
    private static readonly IRelayCommand NoCancel = new RelayCommand(() => { }, () => false);

    private readonly Func<DateOnly, DateOnly, int> _countInRange;

    // False while the constructor sets the two dates: the range is counted once, when both are known.
    private readonly bool _initialized;

    // previous seeds the dialog with a request the USER already confirmed (its dates and format replace the pre-filled ones): the
    // busy dialog shown while the file is written (D-22), and the return to the dialog with its inputs kept (plan 06-13). A
    // dialog completes only once (Pitfall 13), so going back to it means a new instance seeded this way.
    public ExportDialogViewModel(
        DateOnly oldest, DateOnly newest, Func<DateOnly, DateOnly, int> countInRange, ExportRequest? previous = null)
    {
        ArgumentNullException.ThrowIfNull(countInRange);
        _countInRange = countInRange;
        FromDate = previous?.From ?? oldest;
        ToDate = previous?.To ?? newest;
        Format = previous?.Format ?? ArchiveExportFormat.Json;
        DeleteAfterExport = previous?.DeleteAfterExport ?? false;
        _initialized = true;
        Recount();
    }

    public string Heading { get; } = "Export archive";

    public string JsonLabel { get; } = "JSON - all data, structured";

    public string DocxLabel { get; } = "DOCX - a document to read";

    public string RangeHint { get; } = "The start date must not be later than the end date.";

    // Step 2, D-20: the option "Delete the exported ITEMs from the system after export", off by default. When it is on, Export
    // asks the extra confirmation of 3b and the ITEMs are deleted only after the file was written (6b).
    public string DeleteLabel { get; } = "Delete the exported ITEMs from the system after export";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDocxWarningVisible))]
    public partial bool DeleteAfterExport { get; set; }

    // Alternate flow 2b (D-20): with the delete option on and DOCX chosen, a warning that the data of the ITEMs is lost with them,
    // because a DOCX file is a document for reading, not structured data. Shown on the peach pill under the option.
    public string DocxWarning { get; } =
        "A DOCX file is a document for reading: it does not keep the ITEMs' data in structured form, so that data is lost once the "
        + "ITEMs are deleted. Choose JSON to keep it.";

    public bool IsDocxWarningVisible => IsDocx && DeleteAfterExport;

    // D-22, Pitfall 13: the busy state while the file is written. The dialog is shown again with the confirmed request, the
    // exporting line replaces the count line, every input and both buttons are disabled, Esc and Enter do nothing, and no command
    // completes it: the code that opened it closes it with Finish when the write ends. MainWindow refuses to close meanwhile
    // (Pitfall 18). Set once, at creation.
    public bool IsBusy { get; init; }

    // The From and To fields, the format, the delete option and the buttons are enabled only outside the busy state.
    public bool IsEditable => !IsBusy;

    // The line under the format: the exporting line while busy, else the count line.
    public string StatusText => IsBusy ? "Exporting…" : CountText;

    // While busy no generic "cancel the open dialog" path (a window close, a dismissal) can end the dialog.
    public override IRelayCommand CancelCommand => IsBusy ? NoCancel : base.CancelCommand;

    // Ends the busy state: closes the dialog (the caller ignores the result). Does nothing outside the busy state.
    public void Finish()
    {
        if (IsBusy)
        {
            Complete(Request());
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FromText), nameof(FromSelection), nameof(IsRangeInvalid), nameof(IsRangeHintVisible))]
    public partial DateOnly FromDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToText), nameof(ToSelection), nameof(IsRangeInvalid), nameof(IsRangeHintVisible))]
    public partial DateOnly ToDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsJson), nameof(IsDocx), nameof(IsDocxWarningVisible))]
    public partial ArchiveExportFormat Format { get; set; }

    // The number of ARCHIVED ITEMs in the range, as of the last date change (0 for an impossible range).
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText), nameof(StatusText))]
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

    private bool CanConfirm() => !IsBusy && !IsRangeInvalid && Count > 0;

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        if (CanConfirm())
        {
            Complete(Request());
        }
    }

    private ExportRequest Request() => new(FromDate, ToDate, Format, DeleteAfterExport);
}
