using System.ComponentModel;
using Todo2026.App.Services;
using Todo2026.App.Services.Export;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.Tests;

// The export dialog of Export ARCHIVE (step 2, alternate flow 2a, D-20): the count line, the impossible-range hint, the format
// choice and when Export may be confirmed. The count comes from a function, as the page passes ArchiveService.CountInRange.
[TestClass]
public sealed class ExportDialogViewModelTests
{
    private static readonly DateOnly Oldest = new(2026, 11, 1);
    private static readonly DateOnly Newest = new(2026, 11, 30);

    // Three ITEMs archived on 11-01, 11-15 and 11-30: the count of an inclusive range, as the Core service counts it.
    private static readonly DateOnly[] ArchivedDates = [new(2026, 11, 1), new(2026, 11, 15), new(2026, 11, 30)];

    private static int Count(DateOnly from, DateOnly to) => ArchivedDates.Count(date => date >= from && date <= to);

    private static ExportDialogViewModel NewDialog() => new(Oldest, Newest, Count);

    [TestMethod, TestCategory("Unit")]
    public void Opens_OnThePrefilledRange_InJson_WithTheD20Texts()
    {
        var dialog = NewDialog();

        Assert.AreEqual("Export archive", dialog.Heading);
        Assert.AreEqual(Oldest, dialog.FromDate);
        Assert.AreEqual(Newest, dialog.ToDate);
        Assert.AreEqual(DateText.Format(Oldest), dialog.FromText);
        Assert.AreEqual(DateText.Format(Newest), dialog.ToText);
        Assert.AreEqual(ArchiveExportFormat.Json, dialog.Format);
        Assert.IsTrue(dialog.IsJson);
        Assert.IsFalse(dialog.IsDocx);
        Assert.AreEqual("JSON - all data, structured", dialog.JsonLabel);
        Assert.AreEqual("DOCX - a document to read", dialog.DocxLabel);
        Assert.AreEqual("3 ITEM(s) in this range", dialog.CountText);
        Assert.IsFalse(dialog.IsRangeHintVisible);
        Assert.AreEqual("The start date must not be later than the end date.", dialog.RangeHint);
        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
    }

    // The count line follows the dates (step 2: "updated as the USER changes the dates").
    [TestMethod, TestCategory("Unit")]
    public void ChangingToDate_UpdatesTheCountLine()
    {
        var dialog = NewDialog();
        var changed = new List<string?>();
        dialog.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        dialog.PickToCommand.Execute(new DateOnly(2026, 11, 15));

        Assert.AreEqual("2 ITEM(s) in this range", dialog.CountText);
        CollectionAssert.Contains(changed, nameof(ExportDialogViewModel.CountText));
        Assert.AreEqual(DateText.Format(new DateOnly(2026, 11, 15)), dialog.ToText);
    }

    [TestMethod, TestCategory("Unit")]
    public void OneItem_IsCountedAsOne()
    {
        var dialog = NewDialog();

        dialog.PickFromCommand.Execute(new DateOnly(2026, 11, 15));
        dialog.PickToCommand.Execute(new DateOnly(2026, 11, 15));

        Assert.AreEqual("1 ITEM(s) in this range", dialog.CountText);
        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null), "From equal to To is a valid one-day range");
    }

    // 2a: a range with no ARCHIVED ITEM says so and cannot be exported.
    [TestMethod, TestCategory("Unit")]
    public void AnEmptyRange_SaysNoItems_AndDisablesExport()
    {
        var dialog = NewDialog();
        var notified = 0;
        dialog.ConfirmCommand.CanExecuteChanged += (_, _) => notified++;

        dialog.PickFromCommand.Execute(new DateOnly(2026, 11, 2));
        dialog.PickToCommand.Execute(new DateOnly(2026, 11, 14));

        Assert.AreEqual("No items in this range.", dialog.CountText);
        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.IsTrue(notified > 0, "the Export button follows");
        Assert.IsFalse(dialog.IsRangeHintVisible, "an empty range is not an invalid one");
    }

    // From later than To: the hint on the peach pill, and Export disabled; it goes away when the range is valid again.
    [TestMethod, TestCategory("Unit")]
    public void FromLaterThanTo_ShowsTheHint_AndDisablesExport_UntilFixed()
    {
        var dialog = NewDialog();

        dialog.PickFromCommand.Execute(new DateOnly(2026, 11, 20));
        dialog.PickToCommand.Execute(new DateOnly(2026, 11, 10));

        Assert.IsTrue(dialog.IsRangeInvalid);
        Assert.IsTrue(dialog.IsRangeHintVisible);
        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));

        dialog.PickToCommand.Execute(new DateOnly(2026, 11, 30));

        Assert.IsFalse(dialog.IsRangeInvalid);
        Assert.IsFalse(dialog.IsRangeHintVisible);
        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
    }

    // The two radio buttons write one Format; DOCX is what Export returns once chosen.
    [TestMethod, TestCategory("Unit")]
    public async Task ChoosingDocx_SwitchesTheFormat_AndExportReturnsIt()
    {
        var dialog = NewDialog();
        var host = new DialogHost();
        var result = host.ShowAsync(dialog);

        dialog.IsDocx = true;

        Assert.AreEqual(ArchiveExportFormat.Docx, dialog.Format);
        Assert.IsFalse(dialog.IsJson);
        dialog.ConfirmCommand.Execute(null);
        Assert.AreEqual(new ExportRequest(Oldest, Newest, ArchiveExportFormat.Docx), await result);
    }

    [TestMethod, TestCategory("Unit")]
    public void UncheckingARadioButton_ChangesNothing_CheckingTheOtherDecides()
    {
        var dialog = NewDialog();
        dialog.IsDocx = true;

        dialog.IsDocx = false;
        Assert.AreEqual(ArchiveExportFormat.Docx, dialog.Format, "unchecking alone decides nothing");

        dialog.IsJson = true;
        Assert.AreEqual(ArchiveExportFormat.Json, dialog.Format);
        Assert.IsFalse(dialog.IsDocx);
    }

    // A disabled Export never completes the dialog, whatever invokes it.
    [TestMethod, TestCategory("Unit")]
    public void Confirm_OnAnInvalidRange_DoesNotComplete()
    {
        var dialog = NewDialog();
        dialog.PickFromCommand.Execute(new DateOnly(2026, 12, 1));

        dialog.ConfirmCommand.Execute(null);

        Assert.IsFalse(dialog.IsCompleted);
    }

    // Cancel returns nothing (3a).
    [TestMethod, TestCategory("Unit")]
    public async Task Cancel_ReturnsNoRequest()
    {
        var dialog = NewDialog();
        var host = new DialogHost();
        var result = host.ShowAsync(dialog);

        dialog.CancelCommand.Execute(null);

        Assert.IsNull(await result);
    }

    [TestMethod, TestCategory("Unit")]
    public void FormatChange_RaisesIsJsonAndIsDocx()
    {
        var dialog = NewDialog();
        var changed = new List<string?>();
        ((INotifyPropertyChanged)dialog).PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        dialog.Format = ArchiveExportFormat.Docx;

        CollectionAssert.Contains(changed, nameof(ExportDialogViewModel.IsJson));
        CollectionAssert.Contains(changed, nameof(ExportDialogViewModel.IsDocx));
    }

    // ---- The busy state (D-22, Pitfall 13): the dialog shown again while the file is written ----

    private static readonly ExportRequest Confirmed = new(new DateOnly(2026, 11, 15), Newest, ArchiveExportFormat.Docx);

    private static ExportDialogViewModel NewBusyDialog() => new(Oldest, Newest, Count, previous: Confirmed) { IsBusy = true };

    // Seeded with the confirmed request: the same From, To and format; "Exporting…" in place of the count line; nothing enabled.
    [TestMethod, TestCategory("Unit")]
    public void Busy_ShowsExporting_WithTheConfirmedRequest_AndEnablesNothing()
    {
        var dialog = NewBusyDialog();

        Assert.AreEqual("Exporting…", dialog.StatusText);
        Assert.AreEqual(Confirmed.From, dialog.FromDate);
        Assert.AreEqual(Confirmed.To, dialog.ToDate);
        Assert.AreEqual(Confirmed.Format, dialog.Format);
        Assert.IsFalse(dialog.IsEditable, "From, To, the format and the buttons are disabled in the view");
        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.IsFalse(dialog.CancelCommand.CanExecute(null));
    }

    // No command completes the busy dialog: neither Export nor Cancel, nor a generic "cancel the open dialog" path.
    [TestMethod, TestCategory("Unit")]
    public void Busy_IgnoresConfirmAndCancel_OnlyFinishCompletesIt()
    {
        var dialog = NewBusyDialog();
        var host = new DialogHost();
        var shown = host.ShowAsync(dialog);

        dialog.ConfirmCommand.Execute(null);
        dialog.CancelCommand.Execute(null);
        host.Current?.CancelCommand.Execute(null);

        Assert.AreSame(dialog, host.Current);
        Assert.IsFalse(shown.IsCompleted);

        dialog.Finish();

        Assert.IsFalse(host.IsOpen);
        Assert.IsTrue(shown.IsCompleted);
    }

    // Outside the busy state the line is the count line, the inputs are editable, and a seeded dialog keeps the request's inputs.
    [TestMethod, TestCategory("Unit")]
    public void NotBusy_ShowsTheCountLine_AndASeededDialogKeepsTheInputs()
    {
        var dialog = new ExportDialogViewModel(Oldest, Newest, Count, previous: Confirmed);

        Assert.IsFalse(dialog.IsBusy);
        Assert.IsTrue(dialog.IsEditable);
        Assert.AreEqual("2 ITEM(s) in this range", dialog.StatusText);
        Assert.AreEqual(Confirmed.From, dialog.FromDate);
        Assert.AreEqual(Confirmed.Format, dialog.Format);
        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
        Assert.IsTrue(dialog.CancelCommand.CanExecute(null));
    }

    // The status line follows the count while the dialog is not busy.
    [TestMethod, TestCategory("Unit")]
    public void NotBusy_StatusTextFollowsTheCount()
    {
        var dialog = NewDialog();
        var changed = new List<string?>();
        dialog.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        dialog.PickToCommand.Execute(new DateOnly(2026, 11, 15));

        Assert.AreEqual("2 ITEM(s) in this range", dialog.StatusText);
        CollectionAssert.Contains(changed, nameof(ExportDialogViewModel.StatusText));
    }

    // ---- The delete option and its DOCX warning (D-20, alternate flow 2b; plan 06-13) ----

    private const string DocxWarningText =
        "A DOCX file is a document for reading: it does not keep the ITEMs' data in structured form, so that data is lost once the "
        + "ITEMs are deleted. Choose JSON to keep it.";

    // 2b: the warning shows only with DOCX and the delete option on; JSON hides it again.
    [TestMethod, TestCategory("Unit")]
    public void DocxWarning_ShowsOnlyForDocx_WithTheDeleteOption()
    {
        var dialog = NewDialog();
        Assert.AreEqual(DocxWarningText, dialog.DocxWarning);
        Assert.IsFalse(dialog.IsDocxWarningVisible, "JSON, option off");

        dialog.IsDocx = true;
        Assert.IsFalse(dialog.IsDocxWarningVisible, "DOCX, option off");

        dialog.DeleteAfterExport = true;
        Assert.IsTrue(dialog.IsDocxWarningVisible, "DOCX, option on");

        dialog.IsJson = true;
        Assert.IsFalse(dialog.IsDocxWarningVisible, "JSON, option on");
    }

    // The warning follows both inputs: a change of either raises it.
    [TestMethod, TestCategory("Unit")]
    public void DocxWarning_IsRaised_WhenTheFormatOrTheOptionChanges()
    {
        var dialog = NewDialog();
        var changed = new List<string?>();
        dialog.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        dialog.DeleteAfterExport = true;
        Assert.AreEqual(1, changed.Count(name => name == nameof(ExportDialogViewModel.IsDocxWarningVisible)));

        dialog.IsDocx = true;
        Assert.AreEqual(2, changed.Count(name => name == nameof(ExportDialogViewModel.IsDocxWarningVisible)));
    }

    // A seeded dialog with DOCX and the option on shows the warning at once (the return of 3b).
    [TestMethod, TestCategory("Unit")]
    public void ASeededDocxDialog_WithTheOption_ShowsTheWarningAtOnce()
    {
        var dialog = new ExportDialogViewModel(
            Oldest, Newest, Count, new ExportRequest(Oldest, Newest, ArchiveExportFormat.Docx, DeleteAfterExport: true));

        Assert.IsTrue(dialog.IsDocxWarningVisible);
    }
}
