using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The ITEM PAGE in the real window: the page history buttons, the focus visits of the text fields and the native undo
// that stays inside one visit (D-04). Modified gestures cannot be raised in-process (KeyGesture.Matches reads the physical
// modifier state), so the window binding is located and its command executed.
[TestClass]
public sealed class ItemPageViewTests
{
    private static readonly string[] PriorityNames = ["Highest", "High", "Medium", "Low"];

    [TestMethod, TestCategory("Wpf")]
    public void EditTitle_LeaveTheField_UndoButtonRestoresIt_RedoButtonReappliesIt()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            var description = WpfTestHost.Find<TextBox>(window, "ItemPage.Description");

            title.Focus();
            WpfTestHost.DoEvents();
            title.Text = "Pay the rent";
            description.Focus();
            WpfTestHost.DoEvents();

            var undo = WpfTestHost.Find<Button>(window, "History.Undo");
            var redo = WpfTestHost.Find<Button>(window, "History.Redo");
            Assert.IsTrue(undo.IsEnabled, "leaving the field recorded one step");
            Assert.AreEqual("Undo: Edit title", undo.ToolTip);
            Assert.IsFalse(redo.IsEnabled);

            WpfTestHost.Click(undo);
            Assert.AreEqual("Pay rent", title.Text, "Undo brings the persisted Title back");
            Assert.IsFalse(title.CanUndo, "native undo is empty after a page Undo");
            Assert.IsTrue(redo.IsEnabled);
            Assert.AreEqual("Redo: Edit title", redo.ToolTip);

            WpfTestHost.Click(redo);
            Assert.AreEqual("Pay the rent", title.Text, "Redo brings the typed Title again");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void NativeUndo_IsEmptyAfterLeaving_AfterPageUndo_AndAfterSave()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            WpfTestHost.DoIdle();
            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            var description = WpfTestHost.Find<TextBox>(window, "ItemPage.Description");
            var close = WpfTestHost.Find<Button>(window, "ItemPage.Close");
            Assert.IsFalse(title.CanUndo, "loaded Title");

            // AppendText stands for a keystroke: a bound programmatic Text assignment is not a native undo unit on this runtime.
            title.Focus();
            WpfTestHost.DoEvents();
            title.AppendText("x");
            Assert.IsTrue(title.CanUndo, "a typed change is a native undo unit (the check is meaningful)");

            // 1. leaving the field
            description.Focus();
            WpfTestHost.DoIdle();
            Assert.IsFalse(title.CanUndo, "Title after losing the focus");

            // 2. after a page Undo and Redo: the button is invoked like UI Automation does, so the focus stays in the field
            description.AppendText("y");
            Assert.IsTrue(description.CanUndo, "a typed change is a native undo unit");
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));
            WpfTestHost.DoIdle();
            Assert.AreEqual("", description.Text, "the pending typing was committed and undone");
            Assert.IsFalse(description.CanUndo, "Description after a page Undo");
            close.Focus();
            WpfTestHost.DoIdle();
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Redo"));
            WpfTestHost.DoIdle();
            Assert.AreEqual("y", description.Text, "Redo brought the typing back");
            Assert.IsFalse(description.CanUndo, "Description after a page Redo");
            Assert.IsFalse(title.CanUndo, "Title after a page Redo");

            // 3. after Save
            title.Focus();
            WpfTestHost.DoEvents();
            title.AppendText("w");
            Assert.IsTrue(title.CanUndo);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Save"));
            WpfTestHost.DoIdle();
            Assert.IsFalse(title.CanUndo, "Title after Save");
            Assert.IsFalse(description.CanUndo, "Description after Save");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CtrlZ_InTheFocusedTitle_IsNativeOnly_OutsideItIsThePageHistory()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            WpfTestHost.DoIdle();
            var page = (ItemPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
            var ctrlZ = WindowBindingFor(window, Key.Z, ModifierKeys.Control);
            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            var close = WpfTestHost.Find<Button>(window, "ItemPage.Close");

            // In the focused field: only the field's own undo (AppendText stands for a keystroke).
            title.Focus();
            WpfTestHost.DoEvents();
            title.AppendText("x");
            Assert.IsTrue(title.CanUndo);
            Assert.IsTrue(ctrlZ.Command.CanExecute(null), "enabled while a field has the focus, so the key is never swallowed");

            ctrlZ.Command.Execute(null);
            WpfTestHost.DoEvents();

            Assert.AreEqual("Pay rent", title.Text, "the box undid its own typing");
            Assert.AreEqual(0, page.PageUndoCount, "the page history was not touched");

            // A focused field with nothing to undo ignores Ctrl+Z (gap G4).
            ctrlZ.Command.Execute(null);
            WpfTestHost.DoEvents();
            Assert.AreEqual("Pay rent", title.Text, "nothing to undo natively: nothing happens");
            Assert.AreEqual(0, page.PageUndoCount);

            // Outside a text field: the page history. The visit is committed when the focus leaves.
            title.AppendText("y");
            close.Focus();
            WpfTestHost.DoIdle();
            Assert.AreEqual(1, page.PageUndoCount);
            Assert.AreEqual("Pay renty", title.Text);

            ctrlZ.Command.Execute(null);
            WpfTestHost.DoEvents();

            Assert.AreEqual("Pay rent", title.Text, "the page Undo restored the persisted Title");
            Assert.AreEqual(0, page.PageUndoCount);
            Assert.AreEqual(1, page.PageRedoCount);
            Assert.IsFalse(title.CanUndo);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CtrlShiftZ_InTheFocusedTitle_IsNativeRedo()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            WpfTestHost.DoIdle();
            var page = (ItemPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
            var ctrlZ = WindowBindingFor(window, Key.Z, ModifierKeys.Control);
            var ctrlShiftZ = WindowBindingFor(window, Key.Z, ModifierKeys.Control | ModifierKeys.Shift);
            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            title.Focus();
            WpfTestHost.DoEvents();
            title.AppendText("x");
            ctrlZ.Command.Execute(null);
            WpfTestHost.DoEvents();
            Assert.AreEqual("Pay rent", title.Text);
            Assert.IsTrue(title.CanRedo, "the box has something to redo (the check is meaningful)");

            ctrlShiftZ.Command.Execute(null);
            WpfTestHost.DoEvents();

            Assert.AreEqual("Pay rentx", title.Text, "Ctrl+Shift+Z re-applied the typing natively");
            Assert.AreEqual(0, page.PageUndoCount, "the page history was not touched");
            Assert.AreEqual(0, page.PageRedoCount);
        });
    }

    // ITEM-08 tracer: Deadline control -> popup -> calendar day -> draft -> Save -> a fresh BACKLOG card.
    [TestMethod, TestCategory("Wpf")]
    public void DeadlineChosenInTheSelector_IsSaved_AndShownOnTheCard()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var dashboard = (DashboardViewModel)window.DataContext;
            var page = (ItemPageViewModel)dashboard.ActivePage!;
            var today = DateOnly.FromDateTime(page.TodayDisplayDate);
            var deadlineButton = WpfTestHost.Find<Button>(window, "ItemPage.Deadline");
            Assert.AreEqual("", AutomationProperties.GetItemStatus(deadlineButton), "no Deadline yet: icon only");

            WpfTestHost.Click(deadlineButton);
            WpfTestHost.DoIdle();
            var calendar = WpfTestHost.Find<Calendar>(window, "DateSelector.Calendar");
            WpfTestHost.RaiseClick(DayButton(calendar, today.ToDateTime(TimeOnly.MinValue)));
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "DateSelector.Calendar"), "choosing a day closed the popup");
            Assert.AreEqual(DateText.Format(today), AutomationProperties.GetItemStatus(deadlineButton), "the control shows the date");
            Assert.AreEqual("Undo: Set deadline", WpfTestHost.Find<Button>(window, "History.Undo").ToolTip);
            Assert.AreEqual(today, page.Draft.Deadline, "the draft holds the Deadline");

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Save"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Close"));
            WpfTestHost.DoIdle();

            var backlog = (BacklogPageViewModel)dashboard.ActivePage!;
            var card = backlog.Items[0];
            Assert.IsTrue(card.HasExpiredDeadline, "a Deadline of today is expired");
            StringAssert.Contains(card.DeadlineText, DateText.Format(today));
        });
    }

    // ITEM-08 (use case 3b): the small circular "x" exists only while the draft has a Deadline and clears it directly.
    [TestMethod, TestCategory("Wpf")]
    public void XButton_IsShownOnlyWithADeadline_AndClearsWithoutOpeningTheSelector()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var page = (ItemPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Deadline.Clear"), "no Deadline, no x");

            page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 20));
            WpfTestHost.DoEvents();

            Assert.IsTrue(WpfTestHost.Exists(window, "ItemPage.Deadline.Clear"), "the x shows while a Deadline is set");
            var clear = WpfTestHost.Find<Button>(window, "ItemPage.Deadline.Clear");
            Assert.AreEqual("Clear deadline", clear.ToolTip);
            Assert.AreSame(Application.Current.FindResource("Style.IconButton.CircularSmall"), clear.Style);

            WpfTestHost.Click(clear);
            WpfTestHost.DoIdle();

            Assert.IsNull(page.Draft.Deadline, "the x cleared the draft Deadline");
            Assert.IsFalse(WpfTestHost.Exists(window, "DateSelector.Calendar"), "the selector was never opened");
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Deadline.Clear"), "the x is gone with the Deadline");
            Assert.AreSame(WpfTestHost.Find<Button>(window, "ItemPage.Deadline"), FocusManager.GetFocusedElement(window), "focus stays on the Deadline control");
            Assert.AreEqual("Undo: Clear deadline", WpfTestHost.Find<Button>(window, "History.Undo").ToolTip);
        });
    }

    // ITEM-08 (use case 3b): "Clear" inside the selector clears the Deadline and closes it; without a Deadline it is not there.
    [TestMethod, TestCategory("Wpf")]
    public void ClearInsideTheSelector_ClearsAndCloses()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var page = (ItemPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
            var deadlineButton = WpfTestHost.Find<Button>(window, "ItemPage.Deadline");

            WpfTestHost.Click(deadlineButton);
            WpfTestHost.DoIdle();
            Assert.IsTrue(WpfTestHost.Exists(window, "DateSelector.Calendar"), "the selector is open");
            Assert.IsFalse(WpfTestHost.Exists(window, "DateSelector.Clear"), "no Deadline: no Clear in the selector");
            WpfTestHost.PressKey(Keyboard.FocusedElement, Key.Escape);
            WpfTestHost.DoIdle();

            page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 20));
            WpfTestHost.Click(deadlineButton);
            WpfTestHost.DoIdle();
            Assert.IsTrue(WpfTestHost.Exists(window, "DateSelector.Clear"), "a Deadline is set: Clear is shown");

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "DateSelector.Clear"));
            WpfTestHost.DoIdle();

            Assert.IsNull(page.Draft.Deadline, "Clear cleared the draft Deadline");
            Assert.IsFalse(WpfTestHost.Exists(window, "DateSelector.Calendar"), "Clear closed the selector");
            Assert.AreSame(deadlineButton, FocusManager.GetFocusedElement(window), "focus is back on the Deadline control");
        });
    }

    // T-3-20, use case 3b: the first Esc inside the selector closes only the selector.
    [TestMethod, TestCategory("Wpf")]
    public void EscInsideTheSelector_ClosesOnlyTheSelector()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var page = (ItemPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
            page.SetDeadlineCommand.Execute(new DateOnly(2026, 11, 20));
            var draft = page.Draft;
            var deadlineButton = WpfTestHost.Find<Button>(window, "ItemPage.Deadline");

            WpfTestHost.Click(deadlineButton);
            WpfTestHost.DoIdle();
            Assert.IsTrue(WpfTestHost.Exists(window, "DateSelector.Calendar"));
            Assert.IsTrue(page.HasChanges, "the page has unsaved changes, so a leaking Esc would ask first");
            Assert.IsInstanceOfType<CalendarDayButton>(Keyboard.FocusedElement, "keyboard focus moved into the selector");

            WpfTestHost.PressKey(Keyboard.FocusedElement, Key.Escape);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "DateSelector.Calendar"), "the popup is closed");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), "the ITEM PAGE is still shown");
            Assert.IsFalse(WpfTestHost.Exists(window, "UnsavedDialog.Heading"), "no unsaved-changes dialog");
            Assert.AreEqual(draft, page.Draft, "the draft is unchanged");
            Assert.AreSame(deadlineButton, FocusManager.GetFocusedElement(window), "focus is back on the Deadline control");
        });
    }

    // D-02: the selector shows the DRAFT Deadline each time it opens, also after an unsaved change; none means no selection
    // and the month of today.
    [TestMethod, TestCategory("Wpf")]
    public void ReopeningTheSelector_ShowsTheDraftDeadline()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var page = (ItemPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
            var today = page.TodayDisplayDate;
            var chosen = new DateTime(today.Year, today.Month, today.Day == 1 ? 2 : 1);
            var deadlineButton = WpfTestHost.Find<Button>(window, "ItemPage.Deadline");

            WpfTestHost.Click(deadlineButton);
            WpfTestHost.DoIdle();
            var calendar = WpfTestHost.Find<Calendar>(window, "DateSelector.Calendar");
            Assert.IsNull(calendar.SelectedDate, "no Deadline: no selection");
            Assert.AreEqual(today.Month, calendar.DisplayDate.Month, "the month of today");
            WpfTestHost.RaiseClick(DayButton(calendar, chosen));
            WpfTestHost.DoIdle();
            Assert.IsTrue(page.HasChanges, "the picked Deadline is not saved");

            WpfTestHost.Click(deadlineButton);
            WpfTestHost.DoIdle();
            calendar = WpfTestHost.Find<Calendar>(window, "DateSelector.Calendar");
            Assert.AreEqual(chosen, calendar.SelectedDate, "the selector shows the draft Deadline, not the persisted value");
            WpfTestHost.PressKey(Keyboard.FocusedElement, Key.Escape);
            WpfTestHost.DoIdle();

            page.ClearDeadlineCommand.Execute(null);
            WpfTestHost.Click(deadlineButton);
            WpfTestHost.DoIdle();
            calendar = WpfTestHost.Find<Calendar>(window, "DateSelector.Calendar");
            Assert.IsNull(calendar.SelectedDate, "after Clear: no selection");
            Assert.AreEqual(today.Month, calendar.DisplayDate.Month, "after Clear: the month of today");
        });
    }

    // ITEM-07: the Priority control always shows the flag and the value; its popup lists the four choices in order, marks the
    // draft one, and a choice sets the draft Priority, closes the popup and returns the focus to the control.
    [TestMethod, TestCategory("Wpf")]
    public void PriorityChosenInThePopup_IsTheDraftPriority_AndThePopupCloses()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var page = (ItemPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
            var priorityButton = WpfTestHost.Find<Button>(window, "ItemPage.Priority");
            Assert.AreEqual("Medium", AutomationProperties.GetItemStatus(priorityButton));
            Assert.AreSame(Application.Current.FindResource("Icon.Flag"), FindDescendant<System.Windows.Shapes.Path>(priorityButton)!.Data, "the flag icon");
            Assert.AreEqual("Medium", FindDescendant<TextBlock>(priorityButton)!.Text, "icon and value, always");

            WpfTestHost.Click(priorityButton);
            WpfTestHost.DoIdle();
            var options = PriorityNames
                .Select(name => WpfTestHost.Find<Button>(window, "ItemPage.Priority." + name))
                .ToList();
            var tops = options.Select(option => option.TranslatePoint(new Point(0, 0), options[0]).Y).ToList();
            CollectionAssert.AreEqual(tops.OrderBy(top => top).ToList(), tops, "Highest, High, Medium, Low from top to bottom");
            Assert.AreEqual(4, tops.Distinct().Count());
            Assert.AreEqual("Selected", AutomationProperties.GetItemStatus(options[2]), "the draft Priority is marked");
            Assert.AreEqual("", AutomationProperties.GetItemStatus(options[1]));
            var blue = ((SolidColorBrush)Application.Current.FindResource("Brush.Pastel.Blue")).Color;
            Assert.AreEqual(blue, ((SolidColorBrush)options[2].Background).Color, $"the current choice is tinted (tag {options[2].Tag})");
            Assert.AreNotEqual(blue, ((SolidColorBrush)options[1].Background).Color, "the others are not");
            StringAssert.StartsWith(AutomationProperties.GetAutomationId((DependencyObject)Keyboard.FocusedElement), "ItemPage.Priority.", "keyboard focus moved into the popup");

            WpfTestHost.Click(options[1]);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Priority.High"), "choosing a value closed the popup");
            Assert.AreEqual(Priority.High, page.Draft.Priority);
            Assert.AreEqual("High", AutomationProperties.GetItemStatus(priorityButton));
            Assert.AreEqual("High", FindDescendant<TextBlock>(priorityButton)!.Text);
            Assert.AreEqual("Undo: Set priority 'High'", WpfTestHost.Find<Button>(window, "History.Undo").ToolTip);
            Assert.AreSame(priorityButton, FocusManager.GetFocusedElement(window), "focus is back on the Priority control");

            // Choosing the current value closes the popup too and changes nothing.
            WpfTestHost.Click(priorityButton);
            WpfTestHost.DoIdle();
            Assert.AreEqual("Selected", AutomationProperties.GetItemStatus(WpfTestHost.Find<Button>(window, "ItemPage.Priority.High")));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Priority.High"));
            WpfTestHost.DoIdle();
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Priority.High"));
            Assert.AreEqual(1, page.PageUndoCount, "the same value added no step");
        });
    }

    // T-3-20: the first Esc inside the Priority popup closes only the popup.
    [TestMethod, TestCategory("Wpf")]
    public void EscInThePriorityPopup_ClosesOnlyThePopup()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var page = (ItemPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
            page.SetPriorityCommand.Execute(Priority.Low);
            var draft = page.Draft;
            var priorityButton = WpfTestHost.Find<Button>(window, "ItemPage.Priority");

            WpfTestHost.Click(priorityButton);
            WpfTestHost.DoIdle();
            Assert.IsTrue(WpfTestHost.Exists(window, "ItemPage.Priority.Low"));
            Assert.IsTrue(page.HasChanges, "the page has unsaved changes, so a leaking Esc would ask first");
            var focusedId = AutomationProperties.GetAutomationId((DependencyObject)Keyboard.FocusedElement);
            StringAssert.StartsWith(focusedId, "ItemPage.Priority.", "keyboard focus moved into the popup, onto one of the choices");

            WpfTestHost.PressKey(Keyboard.FocusedElement, Key.Escape);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Priority.Low"), "the popup is closed");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), "the ITEM PAGE is still shown");
            Assert.IsFalse(WpfTestHost.Exists(window, "UnsavedDialog.Heading"), "no unsaved-changes dialog");
            Assert.AreEqual(draft, page.Draft, "the draft is unchanged");
            Assert.AreSame(priorityButton, FocusManager.GetFocusedElement(window), "focus is back on the Priority control");
        });
    }

    // ui-ux-specs §1.11 (D-10): close, Priority, Deadline from left to right.
    [TestMethod, TestCategory("Wpf")]
    public void TopBar_IsCloseThenPriorityThenDeadline()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var close = WpfTestHost.Find<Button>(window, "ItemPage.Close");
            var priority = WpfTestHost.Find<Button>(window, "ItemPage.Priority");
            var deadline = WpfTestHost.Find<Button>(window, "ItemPage.Deadline");

            var left = new[] { close, priority, deadline }.Select(button => button.TranslatePoint(new Point(0, 0), window).X).ToList();

            Assert.IsTrue(left[0] < left[1] && left[1] < left[2], $"Close, Priority, Deadline from left to right: {string.Join(", ", left)}");
        });
    }

    // Sets the draft Reminder the way the USER does: through the editor dialog, answered by its view model.
    private static void SetReminderThroughTheEditor(MainWindow window, DateOnly date, string interval)
    {
        var dashboard = (DashboardViewModel)window.DataContext;
        var page = (ItemPageViewModel)dashboard.ActivePage!;
        page.EditReminderCommand.Execute(null);
        var editor = (ReminderEditorDialogViewModel)dashboard.Dialogs.Current!;
        editor.SelectedDate = date.ToDateTime(TimeOnly.MinValue);
        editor.IntervalText = interval;
        editor.ConfirmCommand.Execute(null);
        WpfTestHost.DoIdle();
    }

    // ITEM-09, ITEM-10: the refresh icon and the small "x" sit right after the Reminder control and exist only when they apply;
    // clicking them edits the draft Reminder and the focus stays on the Reminder control.
    [TestMethod, TestCategory("Wpf")]
    public void RefreshAndClear_AreShownOnlyWhenTheyApply()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var page = (ItemPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
            var today = DateOnly.FromDateTime(page.TodayDisplayDate);
            var reminder = WpfTestHost.Find<Button>(window, "ItemPage.Reminder");
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Reminder.Refresh"), "no Reminder, no refresh");
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Reminder.Clear"), "no Reminder, no x");

            SetReminderThroughTheEditor(window, today.AddDays(3), "7");
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Reminder.Refresh"), "a Reminder that is not expired has no refresh");
            Assert.IsTrue(WpfTestHost.Exists(window, "ItemPage.Reminder.Clear"), "the x shows with a Reminder");
            var clear = WpfTestHost.Find<Button>(window, "ItemPage.Reminder.Clear");
            Assert.AreEqual("Clear reminder", clear.ToolTip);
            Assert.AreSame(Application.Current.FindResource("Style.IconButton.CircularSmall"), clear.Style);

            SetReminderThroughTheEditor(window, today.AddDays(-10), "7");
            Assert.IsTrue(WpfTestHost.Exists(window, "ItemPage.Reminder.Refresh"), "an expired recurring Reminder has a refresh");
            Assert.IsTrue(WpfTestHost.Exists(window, "ItemPage.Reminder.Clear"));
            var refresh = WpfTestHost.Find<Button>(window, "ItemPage.Reminder.Refresh");
            Assert.AreEqual("Refresh reminder", refresh.ToolTip);
            Assert.AreSame(Application.Current.FindResource("Style.IconButton.CircularSmall"), refresh.Style);
            Assert.AreSame(Application.Current.FindResource("Icon.Refresh"), FindDescendant<System.Windows.Shapes.Path>(refresh)!.Data, "the arrow-path icon");

            WpfTestHost.Click(refresh);
            WpfTestHost.DoIdle();

            var next = new ReminderDraft(today.AddDays(4), 7);
            Assert.AreEqual(next, page.Draft.Reminder, "the next occurrence after today, the interval kept");
            Assert.AreEqual(DateText.FormatReminder(next), AutomationProperties.GetItemStatus(reminder), "the control shows the new date");
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Reminder.Refresh"), "no longer expired: the refresh is gone");
            Assert.AreSame(reminder, FocusManager.GetFocusedElement(window), "focus stays on the Reminder control");
            Assert.AreEqual("Undo: Refresh reminder", WpfTestHost.Find<Button>(window, "History.Undo").ToolTip);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Reminder.Clear"));
            WpfTestHost.DoIdle();

            Assert.IsNull(page.Draft.Reminder);
            Assert.AreEqual("", AutomationProperties.GetItemStatus(reminder), "only the bell is left");
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Reminder.Clear"));
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Reminder.Refresh"));
            Assert.AreSame(reminder, FocusManager.GetFocusedElement(window), "focus stays on the Reminder control");
        });
    }

    // The Title-required message and the hint of the tag bar (ui-ux-specs 2.4 Rules, plan 04-07): both are collapsed until there is something to say.
    private static readonly string[] OnlyTheTitleRequiredMessage = ["ItemPage.TitleRequired", "ItemPage.TagHint"];

    private static readonly string[] TopBarOrder =
    [
        "ItemPage.Close",
        "ItemPage.Priority",
        "ItemPage.Deadline",
        "ItemPage.Deadline.Clear",
        "ItemPage.Reminder",
        "ItemPage.Reminder.Refresh",
        "ItemPage.Reminder.Clear",
        "History.Undo",
        "History.Redo",
        "ItemPage.Save",
    ];

    // Opens a fresh ITEM PAGE with a Deadline and an expired recurring Reminder (the widest top bar the page can have).
    private static ItemPageViewModel OpenWithEveryPropertySet(MainWindow window)
    {
        CreateAndOpen(window, "Pay rent");
        var page = (ItemPageViewModel)((DashboardViewModel)window.DataContext).ActivePage!;
        var today = DateOnly.FromDateTime(page.TodayDisplayDate);
        page.SetDeadlineCommand.Execute(today.AddDays(2));
        SetReminderThroughTheEditor(window, today.AddDays(-10), "7");
        WpfTestHost.DoIdle();
        return page;
    }

    private static void CollectVisible<T>(DependencyObject node, List<T> found)
        where T : FrameworkElement
    {
        if (node is T { IsVisible: true } match)
        {
            found.Add(match);
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            CollectVisible(VisualTreeHelper.GetChild(node, i), found);
        }
    }

    // ITEM-22, ui-ux-specs §1.11 (D-10): close and the properties on the left in the spec order, each "x" and the refresh icon
    // right after their control, free space, then Undo, Redo and Save at the right edge of the page.
    [TestMethod, TestCategory("Wpf")]
    public void TopBar_HasTheSpecOrder_PropertiesLeft_ActionsRight()
    {
        MainWindowHost.Run(window =>
        {
            OpenWithEveryPropertySet(window);
            var pageView = WpfTestHost.Find<UserControl>(window, "Page.Item");
            var close = WpfTestHost.Find<Button>(window, "ItemPage.Close");
            var closeTop = close.TranslatePoint(new Point(0, 0), window).Y;

            // Every visible button on the row of Close, from left to right, is exactly the planned top bar.
            var buttons = new List<Button>();
            CollectVisible(pageView, buttons);
            var topBar = buttons
                .Where(button =>
                {
                    var centre = button.TranslatePoint(new Point(0, button.ActualHeight / 2), window).Y;
                    return centre >= closeTop && centre <= closeTop + close.ActualHeight;
                })
                .OrderBy(button => button.TranslatePoint(new Point(0, 0), window).X)
                .Select(button => AutomationProperties.GetAutomationId(button))
                .ToList();
            CollectionAssert.AreEqual(TopBarOrder, topBar, $"the top bar from left to right: {string.Join(", ", topBar)}");

            // Close is at the left edge of the page, Save at its right edge: the properties left, the actions right.
            var pageLeft = pageView.TranslatePoint(new Point(0, 0), window).X;
            var save = WpfTestHost.Find<Button>(window, "ItemPage.Save");
            var pageRight = pageLeft + pageView.ActualWidth;
            var saveRight = save.TranslatePoint(new Point(save.ActualWidth, 0), window).X;
            Assert.AreEqual(pageLeft, close.TranslatePoint(new Point(0, 0), window).X, 1, "Close is at the left edge of the page");
            Assert.AreEqual(pageRight, saveRight, 1, "Save is at the right edge of the page");

            // The page inset: the content panel sits Inset.Page and Inset.Panel inside the window, so Save is that far from its edge.
            var inset = ((Thickness)Application.Current.FindResource("Inset.Page")).Right + ((Thickness)Application.Current.FindResource("Inset.Panel")).Right;
            Assert.AreEqual(((FrameworkElement)window.Content).ActualWidth - inset, saveRight, 1, "Save is within the page inset of the window's right edge");

            // The free space sits between the Reminder group and Undo: the largest gap of the bar.
            var edges = TopBarOrder
                .Select(id => WpfTestHost.Find<Button>(window, id))
                .Select(button => (Left: button.TranslatePoint(new Point(0, 0), window).X, Right: button.TranslatePoint(new Point(button.ActualWidth, 0), window).X))
                .ToList();
            var gaps = Enumerable.Range(1, edges.Count - 1).Select(i => edges[i].Left - edges[i - 1].Right).ToList();
            var undoIndex = TopBarOrder.ToList().IndexOf("History.Undo");
            Assert.AreEqual(gaps.Max(), gaps[undoIndex - 1], "the free space is between the Reminder group and Undo");
        });
    }

    // ITEM-22, ui-ux-specs §1.11: no labels, a full-width single column, placeholders instead of captions.
    [TestMethod, TestCategory("Wpf")]
    public void Column_IsFullWidth_WithPlaceholdersAndNoLabels()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            var description = WpfTestHost.Find<TextBox>(window, "ItemPage.Description");
            var column = (FrameworkElement)VisualTreeHelper.GetParent(title);
            Assert.AreSame(column, VisualTreeHelper.GetParent(description), "both fields are in the one column");

            Assert.IsTrue(column.ActualWidth > 0);
            Assert.AreEqual(column.ActualWidth, title.ActualWidth, 0.5, "the Title spans the column");
            Assert.AreEqual(column.ActualWidth, description.ActualWidth, 0.5, "the Description spans the column");
            Assert.AreEqual(WpfTestHost.Find<UserControl>(window, "Page.Item").ActualWidth, column.ActualWidth, 0.5, "the column spans the page");
            Assert.AreEqual("Title", title.Tag);
            Assert.AreEqual("Add a description…", description.Tag);

            // Outside the fields themselves the column holds no Label and no text but the Title-required message.
            var labels = new List<Label>();
            CollectVisible(column, labels);
            Assert.AreEqual(0, labels.Count, "no Label");
            var texts = new List<TextBlock>();
            CollectOutsideTextBoxes(column, texts);
            CollectionAssert.AreEqual(
                OnlyTheTitleRequiredMessage,
                texts.Select(text => AutomationProperties.GetAutomationId(text)).ToList(),
                "the only text besides the fields is the Title-required message and the tag-bar hint");
        });
    }

    // All the TextBlocks of the subtree, whatever their visibility, without looking inside the text boxes (their templates hold the placeholders)
    // nor inside buttons (a button's caption, such as "Add link" under the Links, is not a label).
    private static void CollectOutsideTextBoxes(DependencyObject node, List<TextBlock> found)
    {
        if (node is TextBox or System.Windows.Controls.Primitives.ButtonBase)
        {
            return;
        }

        if (node is TextBlock text)
        {
            found.Add(text);
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            CollectOutsideTextBoxes(VisualTreeHelper.GetChild(node, i), found);
        }
    }

    // ITEM-22, D-11: Tab follows the visual order of the top bar, then the Title, then the Description.
    [TestMethod, TestCategory("Wpf")]
    public void TabOrder_FollowsTheTopBarThenTheColumn()
    {
        MainWindowHost.Run(window =>
        {
            OpenWithEveryPropertySet(window);
            var close = WpfTestHost.Find<Button>(window, "ItemPage.Close");
            close.Focus();
            WpfTestHost.DoEvents();
            Assert.AreSame(close, FocusManager.GetFocusedElement(window));

            // The top bar controls that can take focus: a disabled one (Redo, nothing undone yet) is skipped.
            var expected = TopBarOrder
                .Where(id => WpfTestHost.Find<Button>(window, id).IsEnabled)
                .Concat(["ItemPage.Title", "ItemPage.Description"])
                .ToList();
            var visited = new List<string> { "ItemPage.Close" };
            for (var step = 0; step < expected.Count - 1; step++)
            {
                ((UIElement)FocusManager.GetFocusedElement(window)).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                visited.Add(AutomationProperties.GetAutomationId((DependencyObject)FocusManager.GetFocusedElement(window)));
            }

            CollectionAssert.AreEqual(expected, visited, $"Tab order: {string.Join(" > ", visited)}");
            Assert.IsFalse(expected.Contains("History.Redo"), "the check is meaningful: Redo is disabled and skipped");
        });
    }

    // Research Pitfall 7: the press that closes a StaysOpen=false popup also reaches its anchor; the click that completes it must
    // not open the popup again. A real pointer cannot be driven in-process, so the closing press is reported to the toggle.
    [TestMethod, TestCategory("Wpf")]
    public void AnchorToggle_OpensAndCloses_AndIgnoresTheClickThatClosedThePopup()
    {
        WpfTestHost.Run(() =>
        {
            var anchor = new Button { Content = "Anchor" };
            var popup = new Popup { PlacementTarget = anchor, StaysOpen = false, Child = new Border { Child = new TextBlock { Text = "content" } } };
            var toggle = new PopupAnchorToggle(popup, anchor);
            var panel = new StackPanel();
            panel.Children.Add(anchor);
            panel.Children.Add(popup);
            var window = WpfTestHost.Show(panel);
            try
            {
                WpfTestHost.Click(anchor);
                Assert.IsTrue(popup.IsOpen, "a click opens the popup");

                WpfTestHost.Click(anchor);
                Assert.IsFalse(popup.IsOpen, "a click on the anchor while it is open closes it");

                toggle.NotePopupClosed(pointerIsPressingTheAnchor: true);
                WpfTestHost.Click(anchor);
                Assert.IsFalse(popup.IsOpen, "the click that completes the closing press does not reopen it");

                WpfTestHost.Click(anchor);
                Assert.IsTrue(popup.IsOpen, "the next click opens it again");
            }
            finally
            {
                popup.IsOpen = false;
                window.Close();
            }
        });
    }

    private static T? FindDescendant<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match)
            {
                return match;
            }

            if (FindDescendant<T>(child) is { } deep)
            {
                return deep;
            }
        }

        return null;
    }

    // The button of one day of the displayed month (a CalendarDayButton carries its date as DataContext).
    private static Button DayButton(DependencyObject calendar, DateTime date)
    {
        var found = new List<Button>();
        CollectDayButtons(calendar, date.Date, found);
        Assert.AreEqual(1, found.Count, $"exactly one day button for {date:yyyy-MM-dd}");
        return found[0];
    }

    private static void CollectDayButtons(DependencyObject node, DateTime date, List<Button> found)
    {
        if (node is CalendarDayButton { DataContext: DateTime day } button && day.Date == date)
        {
            found.Add(button);
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            CollectDayButtons(VisualTreeHelper.GetChild(node, i), date, found);
        }
    }

    private static KeyBinding WindowBindingFor(Window window, Key key, ModifierKeys modifiers)
    {
        var matches = window.InputBindings.OfType<KeyBinding>()
            .Where(binding => binding.Key == key && binding.Modifiers == modifiers)
            .ToList();
        Assert.AreEqual(1, matches.Count, $"exactly one window binding for {modifiers}+{key}");
        return matches[0];
    }

    // Creates an ITEM through the capture dialog and leaves the window on its ITEM PAGE.
    private static void CreateAndOpen(MainWindow window, string title)
    {
        var dashboard = (DashboardViewModel)window.DataContext;
        dashboard.CommandsByActionId["Backlog.CreateItem"].Execute(null);
        WpfTestHost.DoEvents();
        var capture = WpfTestHost.Find<TextBox>(window, "Capture.Title");
        capture.Text = title;
        WpfTestHost.PressKey(capture, Key.Enter);
        WpfTestHost.DoEvents();
        Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"));

        // The capture dialog's focus restore runs at ContextIdle, after everything else: let it finish, or it would steal the
        // focus from a popup a test opens right away (no USER acts within that millisecond).
        WpfTestHost.DoIdle();
    }
}
