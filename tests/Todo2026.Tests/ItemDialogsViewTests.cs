using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Backlog;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The two dialogs of the ITEM PAGE in the real window: the unsaved-changes dialog (D-05) and the Reminder editor (D-06).
[TestClass]
public sealed class ItemDialogsViewTests
{
    [TestMethod, TestCategory("Wpf")]
    public void UnsavedDialog_InTheRealWindow_ShowsItsTexts_FocusesSave_AndEscCancels()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var pending = dashboard.Dialogs.ShowAsync(new UnsavedChangesDialogViewModel(true));
            WpfTestHost.DoIdle();

            Assert.AreEqual("Unsaved changes", WpfTestHost.Find<TextBlock>(window, "UnsavedDialog.Heading").Text);
            Assert.AreEqual("Save your changes before closing?", WpfTestHost.Find<TextBlock>(window, "UnsavedDialog.Message").Text);
            Assert.IsFalse(WpfTestHost.Exists(window, "UnsavedDialog.TitleRequired"), "no Title sentence with a valid Title");

            var cancel = WpfTestHost.Find<Button>(window, "UnsavedDialog.Cancel");
            var discard = WpfTestHost.Find<Button>(window, "UnsavedDialog.Discard");
            var save = WpfTestHost.Find<Button>(window, "UnsavedDialog.Save");
            Assert.AreSame(save, FocusManager.GetFocusedElement(window), "Save has the initial focus");
            Assert.IsFalse(discard.IsDefault || discard.IsCancel || save.IsDefault || cancel.IsCancel, "no IsDefault or IsCancel: the keys come from the registry");

            var row = (StackPanel)save.Parent;
            CollectionAssert.AreEqual(new[] { cancel, discard, save }, row.Children.Cast<Button>().ToArray(), "the row reads Cancel, Discard, Save");

            WpfTestHost.PressKey((IInputElement)FocusManager.GetFocusedElement(window), Key.Escape);

            Assert.IsTrue(pending.IsCompleted, "Esc completed the dialog");
            Assert.AreEqual(UnsavedChangesChoice.Cancel, pending.Result);
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "the overlay is gone");
        });
    }

    // Open LINK 3d, D-17: the "Open this file?" confirmation gives the initial focus to Cancel, so Enter on an unread dialog runs
    // nothing; Enter on that focus and Esc both complete with false (Cancel).
    [TestMethod, TestCategory("Wpf")]
    public void ConfirmationDialog_WithFocusCancelFirst_FocusesCancel()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var dialog = new ConfirmationDialogViewModel("Open this file?", "setup.EXE can run programs on this computer.", "Open")
            {
                FocusCancelFirst = true,
            };
            var pending = dashboard.Dialogs.ShowAsync(dialog);
            WpfTestHost.DoIdle();

            var cancel = WpfTestHost.Find<Button>(window, "ConfirmDialog.Cancel");
            Assert.AreSame(cancel, FocusManager.GetFocusedElement(window), "Cancel has the initial focus, never Open");
            Assert.AreEqual("Open", (string)WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm").Content);

            WpfTestHost.PressKey((IInputElement)FocusManager.GetFocusedElement(window), Key.Escape);

            Assert.IsTrue(pending.IsCompleted, "Esc completed the dialog");
            Assert.IsFalse(pending.Result, "Esc is Cancel");
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "the overlay is gone");
        });
    }

    // ui-ux-specs 2.1 Confirmation: every other confirmation (the Undo/Redo one of Phase 2 and the others) keeps the initial focus
    // on its primary button.
    [TestMethod, TestCategory("Wpf")]
    public void ConfirmationDialog_ByDefault_FocusesConfirm()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var pending = dashboard.Dialogs.ShowAsync(new ConfirmationDialogViewModel("Undo?", "Undo it?", "Undo"));
            WpfTestHost.DoIdle();

            Assert.AreSame(WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm"), FocusManager.GetFocusedElement(window), "Confirm has the initial focus");

            dashboard.Dialogs.Current!.CancelCommand.Execute(null);
            Assert.IsFalse(pending.Result);
            WpfTestHost.DoIdle();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void UnsavedDialog_ClickingDiscardOrSave_CompletesWithThatChoice()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;

            var discarding = dashboard.Dialogs.ShowAsync(new UnsavedChangesDialogViewModel(true));
            WpfTestHost.DoEvents();
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "UnsavedDialog.Discard"));
            Assert.AreEqual(UnsavedChangesChoice.Discard, discarding.Result);
            WpfTestHost.DoIdle();

            var saving = dashboard.Dialogs.ShowAsync(new UnsavedChangesDialogViewModel(true));
            WpfTestHost.DoEvents();
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "UnsavedDialog.Save"));
            Assert.AreEqual(UnsavedChangesChoice.Save, saving.Result);
            WpfTestHost.DoIdle();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void UnsavedDialog_WithABlankTitle_DisablesSave_StatesWhy_AndFocusesCancel()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var pending = dashboard.Dialogs.ShowAsync(new UnsavedChangesDialogViewModel(false));
            WpfTestHost.DoIdle();

            var sentence = WpfTestHost.Find<TextBlock>(window, "UnsavedDialog.TitleRequired");
            Assert.AreEqual("A title is required to save.", sentence.Text);
            Assert.IsTrue(sentence.IsVisible, "the sentence is visible");
            Assert.IsFalse(WpfTestHost.Find<Button>(window, "UnsavedDialog.Save").IsEnabled, "Save is disabled");
            Assert.IsTrue(WpfTestHost.Find<Button>(window, "UnsavedDialog.Discard").IsEnabled);
            Assert.IsTrue(WpfTestHost.Find<Button>(window, "UnsavedDialog.Cancel").IsEnabled);
            Assert.AreSame(WpfTestHost.Find<Button>(window, "UnsavedDialog.Cancel"), FocusManager.GetFocusedElement(window), "Cancel has the initial focus, never Discard");

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "UnsavedDialog.Cancel"));
            Assert.AreEqual(UnsavedChangesChoice.Cancel, pending.Result);
            WpfTestHost.DoIdle();
        });
    }

    private static readonly DateOnly Today = new(2026, 11, 15);
    private static readonly ReminderDraft Weekly = new(new DateOnly(2026, 11, 20), 7);

    [TestMethod, TestCategory("Wpf")]
    public void ReminderDialog_StartsWithFocusInTheCalendar()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            _ = dashboard.Dialogs.ShowAsync(new ReminderEditorDialogViewModel(Weekly, Today));
            WpfTestHost.DoIdle();

            var calendar = WpfTestHost.Find<Calendar>(window, "ReminderDialog.Calendar");
            var focused = FocusManager.GetFocusedElement(window) as DependencyObject;
            Assert.IsNotNull(focused, "something has focus");
            Assert.IsTrue(IsInside(focused, calendar), $"focus is inside the calendar: {focused}");
            Assert.AreEqual(new DateTime(2026, 11, 20), calendar.SelectedDate, "the calendar shows the given Reminder date");
            Assert.AreEqual("Reminder", WpfTestHost.Find<TextBlock>(window, "ReminderDialog.Heading").Text);

            var interval = WpfTestHost.Find<TextBox>(window, "ReminderDialog.Interval");
            Assert.AreEqual("7", interval.Text, "the interval is shown as text");
            Assert.AreEqual("Repeat every … days (optional)", interval.Tag);

            dashboard.Dialogs.Current!.CancelCommand.Execute(null);
            WpfTestHost.DoIdle();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ReminderDialog_WithoutAReminder_OpensOnTodayWithNoDate()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            _ = dashboard.Dialogs.ShowAsync(new ReminderEditorDialogViewModel(null, Today));
            WpfTestHost.DoIdle();

            var calendar = WpfTestHost.Find<Calendar>(window, "ReminderDialog.Calendar");
            Assert.IsNull(calendar.SelectedDate, "no date is chosen");
            Assert.AreEqual(2026, calendar.DisplayDate.Year);
            Assert.AreEqual(11, calendar.DisplayDate.Month, "the calendar opens on the month of today");
            Assert.AreEqual("", WpfTestHost.Find<TextBox>(window, "ReminderDialog.Interval").Text);
            Assert.IsFalse(WpfTestHost.Find<Button>(window, "ReminderDialog.Confirm").IsEnabled, "Set reminder waits for a date");

            dashboard.Dialogs.Current!.CancelCommand.Execute(null);
            WpfTestHost.DoIdle();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ReminderDialog_PickingADay_EnablesSetReminder_AndConfirmReturnsIt()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var pending = dashboard.Dialogs.ShowAsync(new ReminderEditorDialogViewModel(null, Today));
            WpfTestHost.DoIdle();

            WpfTestHost.Find<Calendar>(window, "ReminderDialog.Calendar").SelectedDate = new DateTime(2026, 12, 24);
            WpfTestHost.DoEvents();
            var confirm = WpfTestHost.Find<Button>(window, "ReminderDialog.Confirm");
            Assert.IsTrue(confirm.IsEnabled, "a date is enough: the interval is optional");

            WpfTestHost.Click(confirm);

            Assert.AreEqual(new ReminderDraft(new DateOnly(2026, 12, 24), null), pending.Result!.Reminder);
            WpfTestHost.DoIdle();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ReminderDialog_EnterInTheInterval_ConfirmsOnlyWhenValid()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var pending = dashboard.Dialogs.ShowAsync(new ReminderEditorDialogViewModel(Weekly, Today));
            WpfTestHost.DoIdle();
            var interval = WpfTestHost.Find<TextBox>(window, "ReminderDialog.Interval");

            interval.Text = "0";
            WpfTestHost.PressKey(interval, Key.Enter);
            Assert.IsFalse(pending.IsCompleted, "Enter with an invalid interval does nothing");
            Assert.IsTrue(WpfTestHost.Exists(window, "ReminderDialog.Confirm"), "the dialog stays open");

            interval.Text = "7";
            WpfTestHost.PressKey(interval, Key.Enter);
            Assert.IsTrue(pending.IsCompleted, "Enter with a valid interval confirms");
            Assert.AreEqual(7, pending.Result!.Reminder!.IntervalDays);
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            WpfTestHost.DoIdle();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ReminderDialog_EscCancels()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var pending = dashboard.Dialogs.ShowAsync(new ReminderEditorDialogViewModel(Weekly, Today));
            WpfTestHost.DoIdle();

            WpfTestHost.PressKey((IInputElement)FocusManager.GetFocusedElement(window), Key.Escape);

            Assert.IsTrue(pending.IsCompleted, "Esc completed the dialog");
            Assert.IsNull(pending.Result, "Esc cancels");
            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "the overlay is gone");
            WpfTestHost.DoIdle();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ReminderDialog_ClearButton_IsShownOnlyWhenAReminderIsSet()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;

            var empty = dashboard.Dialogs.ShowAsync(new ReminderEditorDialogViewModel(null, Today));
            WpfTestHost.DoIdle();
            Assert.IsFalse(WpfTestHost.Exists(window, "ReminderDialog.Clear"), "no Reminder, no Clear reminder button");
            dashboard.Dialogs.Current!.CancelCommand.Execute(null);
            Assert.IsNull(empty.Result);
            WpfTestHost.DoIdle();

            var seeded = dashboard.Dialogs.ShowAsync(new ReminderEditorDialogViewModel(Weekly, Today));
            WpfTestHost.DoIdle();
            var clear = WpfTestHost.Find<Button>(window, "ReminderDialog.Clear");
            Assert.IsTrue(clear.IsVisible, "a Reminder is set, so Clear reminder is visible");
            Assert.AreEqual("Clear reminder", clear.Content);

            WpfTestHost.Click(clear);

            Assert.IsNotNull(seeded.Result, "Clear is not a cancellation");
            Assert.IsNull(seeded.Result.Reminder, "the Clear result carries no Reminder");
            WpfTestHost.DoIdle();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ReminderDialog_HintsFollowTheValues()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var dialog = new ReminderEditorDialogViewModel(null, Today);
            _ = dashboard.Dialogs.ShowAsync(dialog);
            WpfTestHost.DoIdle();
            var interval = WpfTestHost.Find<TextBox>(window, "ReminderDialog.Interval");

            Assert.IsTrue(WpfTestHost.Exists(window, "ReminderDialog.DateHint"), "no date: the date hint shows");
            Assert.AreEqual("Choose a date.", WpfTestHost.Find<TextBlock>(window, "ReminderDialog.DateHint").Text);
            Assert.IsFalse(WpfTestHost.Exists(window, "ReminderDialog.IntervalHint"), "an empty interval is fine");

            dialog.SelectedDate = new DateTime(2026, 12, 1);
            interval.Text = "abc";
            WpfTestHost.DoEvents();
            Assert.IsFalse(WpfTestHost.Exists(window, "ReminderDialog.DateHint"), "a date is chosen");
            Assert.IsTrue(WpfTestHost.Exists(window, "ReminderDialog.IntervalHint"), "abc is not a number of days");
            Assert.AreEqual("Enter a whole number of days, 1 or more.", WpfTestHost.Find<TextBlock>(window, "ReminderDialog.IntervalHint").Text);
            Assert.IsFalse(WpfTestHost.Find<Button>(window, "ReminderDialog.Confirm").IsEnabled, "Set reminder is disabled");

            interval.Text = "7";
            WpfTestHost.DoEvents();
            Assert.IsFalse(WpfTestHost.Exists(window, "ReminderDialog.DateHint"));
            Assert.IsFalse(WpfTestHost.Exists(window, "ReminderDialog.IntervalHint"));
            Assert.IsTrue(WpfTestHost.Find<Button>(window, "ReminderDialog.Confirm").IsEnabled);

            dashboard.Dialogs.Current!.CancelCommand.Execute(null);
            WpfTestHost.DoIdle();
        });
    }

    // Visual parent for visuals, logical parent for the rest (a focused TextBox content element, for instance).
    private static bool IsInside(DependencyObject node, DependencyObject ancestor)
    {
        for (var current = node; current is not null; current = Parent(current))
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    private static DependencyObject? Parent(DependencyObject node) =>
        (node is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : null)
        ?? LogicalTreeHelper.GetParent(node);
}
