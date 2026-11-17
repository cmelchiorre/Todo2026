using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Backlog;

namespace Todo2026.Tests;

// The Reminder editor of Set ITEM Reminder steps 2-5 and alternate flows 2a, 2b, 3a-3d (D-06, D-02).
[TestClass]
public sealed class ReminderEditorDialogViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 15);
    private static readonly ReminderDraft Weekly = new(new DateOnly(2026, 11, 20), 7);

    [TestMethod, TestCategory("Unit")]
    public void Seeded_WithAReminder()
    {
        var dialog = new ReminderEditorDialogViewModel(Weekly, Today);

        Assert.AreEqual(new DateTime(2026, 11, 20), dialog.SelectedDate);
        Assert.AreEqual("7", dialog.IntervalText);
        Assert.AreEqual(new DateTime(2026, 11, 20), dialog.DisplayDate);
        Assert.IsTrue(dialog.IsClearAvailable);
        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
        Assert.IsFalse(dialog.IsDateHintVisible);
        Assert.IsFalse(dialog.IsIntervalHintVisible);
    }

    [TestMethod, TestCategory("Unit")]
    public void Seeded_WithoutAReminder()
    {
        var dialog = new ReminderEditorDialogViewModel(null, Today);

        Assert.IsNull(dialog.SelectedDate);
        Assert.AreEqual("", dialog.IntervalText);
        Assert.AreEqual(new DateTime(2026, 11, 15), dialog.DisplayDate, "the calendar opens on the month of today");
        Assert.IsFalse(dialog.IsClearAvailable);
        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.IsTrue(dialog.IsDateHintVisible);
        Assert.AreEqual("Choose a date.", dialog.DateHint);
    }

    [TestMethod, TestCategory("Unit")]
    public void Texts_AreTheDecidedOnes()
    {
        var dialog = new ReminderEditorDialogViewModel(null, Today);

        Assert.AreEqual("Reminder", dialog.Heading);
        Assert.AreEqual("Repeat every … days (optional)", dialog.IntervalPlaceholder);
        Assert.AreEqual("Set reminder", dialog.ConfirmLabel);
        Assert.AreEqual("Clear reminder", dialog.ClearLabel);
        Assert.AreEqual("Enter a whole number of days, 1 or more.", dialog.IntervalHint);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("")]
    [DataRow("1")]
    [DataRow("7")]
    [DataRow(" 7 ")]
    [DataRow("2147483647")]
    public void IntervalGrammar_AcceptsWithADate(string text)
    {
        var dialog = new ReminderEditorDialogViewModel(null, Today) { SelectedDate = new DateTime(2026, 11, 20), IntervalText = text };

        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null), $"'{text}' enables Set reminder");
        Assert.IsFalse(dialog.IsIntervalHintVisible, $"'{text}' shows no hint");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("0")]
    [DataRow("-1")]
    [DataRow("+3")]
    [DataRow("1.5")]
    [DataRow("1e3")]
    [DataRow("1 000")]
    [DataRow("abc")]
    [DataRow("99999999999")]
    public void IntervalGrammar_RejectsWithADate(string text)
    {
        var dialog = new ReminderEditorDialogViewModel(null, Today) { SelectedDate = new DateTime(2026, 11, 20), IntervalText = text };

        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null), $"'{text}' disables Set reminder");
        Assert.IsTrue(dialog.IsIntervalHintVisible, $"'{text}' shows the hint");
        Assert.AreEqual("Enter a whole number of days, 1 or more.", dialog.IntervalHint);
    }

    [TestMethod, TestCategory("Unit")]
    public void ChoosingADate_EnablesConfirm_AndHidesTheDateHint()
    {
        var dialog = new ReminderEditorDialogViewModel(null, Today);
        var raised = 0;
        dialog.ConfirmCommand.CanExecuteChanged += (_, _) => raised++;
        var changed = new List<string?>();
        dialog.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        dialog.SelectedDate = new DateTime(2026, 11, 20);

        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
        Assert.IsTrue(raised > 0, "CanExecuteChanged is raised");
        Assert.IsFalse(dialog.IsDateHintVisible);
        CollectionAssert.Contains(changed, nameof(ReminderEditorDialogViewModel.IsDateHintVisible));
    }

    [TestMethod, TestCategory("Unit")]
    public void TypingAnInvalidInterval_RaisesTheHintNotification()
    {
        var dialog = new ReminderEditorDialogViewModel(Weekly, Today);
        var changed = new List<string?>();
        dialog.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        dialog.IntervalText = "abc";

        CollectionAssert.Contains(changed, nameof(ReminderEditorDialogViewModel.IsIntervalHintVisible));
        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void ConfirmWithAnEmptyInterval_GivesAOneTimeReminder()
    {
        var host = new DialogHost();
        var dialog = new ReminderEditorDialogViewModel(null, Today) { SelectedDate = new DateTime(2026, 12, 1), IntervalText = "" };
        var result = host.ShowAsync(dialog);

        dialog.ConfirmCommand.Execute(null);

        Assert.AreEqual(new ReminderDraft(new DateOnly(2026, 12, 1), null), result.Result!.Reminder);
        Assert.IsFalse(host.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void ConfirmWithTheSameValues_GivesTheSameReminder()
    {
        var host = new DialogHost();
        var dialog = new ReminderEditorDialogViewModel(Weekly, Today);
        var result = host.ShowAsync(dialog);

        dialog.ConfirmCommand.Execute(null);

        Assert.AreEqual(Weekly, result.Result!.Reminder, "the page compares this with its draft: equal means no change (3c)");
    }

    [TestMethod, TestCategory("Unit")]
    public void ConfirmWithANewIntervalText_GivesTheParsedInterval()
    {
        var host = new DialogHost();
        var dialog = new ReminderEditorDialogViewModel(Weekly, Today) { IntervalText = " 14 " };
        var result = host.ShowAsync(dialog);

        dialog.ConfirmCommand.Execute(null);

        Assert.AreEqual(new ReminderDraft(new DateOnly(2026, 11, 20), 14), result.Result!.Reminder);
    }

    [TestMethod, TestCategory("Unit")]
    public void Clear_GivesAClearResult_OnlyWhenAReminderIsSet()
    {
        var host = new DialogHost();
        var seeded = new ReminderEditorDialogViewModel(Weekly, Today);
        var result = host.ShowAsync(seeded);
        Assert.IsTrue(seeded.ClearCommand.CanExecute(null));

        seeded.ClearCommand.Execute(null);

        Assert.IsNotNull(result.Result, "a Clear result is not a cancellation");
        Assert.IsNull(result.Result.Reminder);

        var empty = new ReminderEditorDialogViewModel(null, Today);
        Assert.IsFalse(empty.ClearCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void Cancel_GivesNull()
    {
        var host = new DialogHost();
        var dialog = new ReminderEditorDialogViewModel(Weekly, Today);
        var result = host.ShowAsync(dialog);

        dialog.CancelCommand.Execute(null);

        Assert.IsNull(result.Result);
        Assert.IsFalse(host.IsOpen);
    }
}
