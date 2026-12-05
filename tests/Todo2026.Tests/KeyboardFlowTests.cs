using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Ctrl+N, Enter and Esc through the real composition (BKLG-17). For a window-level shortcut such as Ctrl+N the window binding
// is located and its command executed; a key a view handles itself is pressed with WpfTestHost.PressControlKey.
[TestClass]
public sealed class KeyboardFlowTests
{
    private static readonly string[] CtrlEnterOnly = ["Ctrl+Enter"];

    [TestMethod, TestCategory("Wpf")]
    public void CtrlN_Enter_Esc_CreateOpenAndCloseTheItem()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var ctrlN = WindowBindingFor(window, Key.N, ModifierKeys.Control);
            Assert.AreSame(dashboard.CommandsByActionId["Backlog.CreateItem"], ctrlN.Command);

            ctrlN.Command.Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));

            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "Pay rent";
            WpfTestHost.PressKey(title, Key.Enter);

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), "Enter in the Title field created the ITEM and opened it");
            Assert.AreEqual("Pay rent", WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text);

            WpfTestHost.PressKey(window, Key.Escape);

            Assert.IsFalse(WpfTestHost.Exists(window, "Page.Item"));
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"));
            var firstCard = WpfTestHost.Find<UserControl>(window, "Backlog.Card");
            Assert.AreEqual("Pay rent", AutomationProperties.GetName(firstCard));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EnterWithABlankTitle_DoesNothing()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId["Backlog.CreateItem"].Execute(null);
            WpfTestHost.DoEvents();

            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "   ";
            WpfTestHost.PressKey(title, Key.Enter);

            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"), "the dialog stays open");
            Assert.IsFalse(WpfTestHost.Exists(window, "Page.Item"));
            Assert.IsFalse(WpfTestHost.Exists(window, "Backlog.Card"), "no ITEM was created");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EscInTheDialog_CancelsTheDialog_AndStaysOnTheBacklog()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId["Backlog.CreateItem"].Execute(null);
            WpfTestHost.DoEvents();

            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "Typed but cancelled";
            WpfTestHost.PressKey(title, Key.Escape);

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "Esc cancelled the dialog");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"), "Esc never reached EditItem.Close");
            Assert.IsFalse(WpfTestHost.Exists(window, "Backlog.Card"));
            Assert.IsFalse(dashboard.IsItemPageOpen);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CtrlNWhileTheDialogIsOpen_DoesNotOpenASecondDialog()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var ctrlN = WindowBindingFor(window, Key.N, ModifierKeys.Control);
            ctrlN.Command.Execute(null);
            WpfTestHost.DoEvents();
            var first = dashboard.Dialogs.Current;
            Assert.IsNotNull(first);

            Assert.IsFalse(ctrlN.Command.CanExecute(null), "Ctrl+N cannot execute behind a dialog");
            if (ctrlN.Command.CanExecute(null))
            {
                ctrlN.Command.Execute(null);
            }

            Assert.AreSame(first, dashboard.Dialogs.Current);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CtrlShiftN_HasNoBinding()
    {
        MainWindowHost.Run(window =>
        {
            var bindings = window.InputBindings.OfType<KeyBinding>()
                .Where(binding => binding.Key == Key.N)
                .ToList();

            Assert.AreEqual(1, bindings.Count);
            Assert.AreEqual(ModifierKeys.Control, bindings[0].Modifiers);
        });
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
    }

    [TestMethod, TestCategory("Wpf")]
    public void CtrlS_SavesTheTypedTitle_WhileTheFieldHasFocus()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var ctrlS = WindowBindingFor(window, Key.S, ModifierKeys.Control);
            var save = WpfTestHost.Find<Button>(window, "ItemPage.Save");
            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            title.Focus();
            WpfTestHost.DoEvents();
            title.Text = "Pay the rent";
            Assert.IsTrue(ctrlS.Command.CanExecute(null));

            ctrlS.Command.Execute(null);
            WpfTestHost.DoEvents();

            Assert.IsFalse(save.IsEnabled, "Save is disabled after Ctrl+S");
            Assert.IsFalse(ctrlS.Command.CanExecute(null), "a second Ctrl+S does nothing");
            Assert.AreSame(title, FocusManager.GetFocusedElement(window), "the Title box keeps the focus");

            // The store has the typed Title: the fresh BACKLOG page re-reads it.
            WpfTestHost.PressKey(window, Key.Escape);
            var firstCard = WpfTestHost.Find<UserControl>(window, "Backlog.Card");
            Assert.AreEqual("Pay the rent", AutomationProperties.GetName(firstCard));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CtrlT_FocusesTheTitle_AndSelectsAll()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            var ctrlT = WindowBindingFor(window, Key.T, ModifierKeys.Control);
            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            Assert.IsTrue(ctrlT.Command.CanExecute(null));

            ctrlT.Command.Execute(null);
            WpfTestHost.DoEvents();

            Assert.AreSame(title, FocusManager.GetFocusedElement(window), "the Title is the focused element");
            Assert.AreEqual("Pay rent".Length, title.SelectionLength, "its whole text is selected");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void OpeningThePage_GivesNoFieldTheFocus()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            WpfTestHost.DoIdle();

            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            var description = WpfTestHost.Find<TextBox>(window, "ItemPage.Description");
            Assert.IsFalse(title.IsKeyboardFocused, "Title keyboard focus");
            Assert.IsFalse(description.IsKeyboardFocused, "Description keyboard focus");
            Assert.IsNotInstanceOfType<TextBox>(FocusManager.GetFocusedElement(window), "no field has logical focus");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void LoadedAndSavedText_HasNoNativeUndo()
    {
        MainWindowHost.Run(window =>
        {
            CreateAndOpen(window, "Pay rent");
            WpfTestHost.DoIdle();
            var title = WpfTestHost.Find<TextBox>(window, "ItemPage.Title");
            var description = WpfTestHost.Find<TextBox>(window, "ItemPage.Description");
            Assert.IsFalse(title.CanUndo, "loaded Title");
            Assert.IsFalse(description.CanUndo, "loaded Description");

            // Typed text is an undo unit (AppendText stands for a keystroke; a bound programmatic Text assignment is not one
            // on this runtime, so it could not prove the reset).
            title.AppendText("x");
            Assert.IsTrue(title.CanUndo, "a typed change is an undo unit (the check is meaningful)");

            WindowBindingFor(window, Key.S, ModifierKeys.Control).Command.Execute(null);
            WpfTestHost.DoIdle();
            Assert.IsFalse(title.CanUndo, "Title after Save");
            Assert.IsFalse(description.CanUndo, "Description after Save");
        });
    }

    // UI-07, D-08, C-2 (USER 2026-11-27): Tab reaches an ARCHIVE card and Enter opens that ITEM for viewing (Archive.OpenItem,
    // "also Enter on the focused card"); until now only a double-click opened it.
    [TestMethod, TestCategory("Wpf")]
    public void Archive_TabToACard_ThenEnter_OpensThatItemForViewing()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var archive = ShowArchiveWith(window, provider, "Filed taxes", "Renewed passport");

            var card = TabUntil<ArchiveCardView>(window, WpfTestHost.Find<RadioButton>(window, "Nav.Archive"));
            Assert.AreSame(archive.Items[0], card.DataContext, "Tab reaches the first card of the list first");
            var expected = archive.Items[0].Id;

            WpfTestHost.PressKey(card, Key.Enter);
            WpfTestHost.DoIdle();

            var page = dashboard.ActivePage as ItemPageViewModel;
            Assert.IsNotNull(page, "Enter on the focused card opened an ITEM PAGE");
            Assert.AreEqual(expected, page.Id, "the ITEM of the focused card");
            Assert.IsTrue(page.IsReadOnly, "an archived ITEM opens for viewing");
        });
    }

    // UI-07 adjacency edge, Open ITEM for Viewing 1a: Enter on the focused Reopen button of a card is that button's action only.
    [TestMethod, TestCategory("Wpf")]
    public void Archive_EnterOnTheReopenButton_AsksToReopen_AndDoesNotOpenTheItem()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            ShowArchiveWith(window, provider, "Filed taxes", "Renewed passport");
            var reopen = WpfTestHost.Find<Button>(window, "Archive.Card.Reopen");
            reopen.Focus();
            WpfTestHost.DoEvents();

            WpfTestHost.PressKey(reopen, Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsInstanceOfType<ConfirmationDialogViewModel>(dashboard.Dialogs.Current, "Enter on Reopen asks to reopen");
            Assert.IsInstanceOfType<ArchivePageViewModel>(dashboard.ActivePage, "the ITEM did not open");
            dashboard.Dialogs.Current!.CancelCommand.Execute(null);
            WpfTestHost.DoIdle();
        });
    }

    // UI-07, D-08: on the BACKLOG, Tab reaches a card and Enter opens it for editing (Backlog.OpenEditItem had no keyboard path).
    [TestMethod, TestCategory("Wpf")]
    public void Backlog_TabToACard_ThenEnter_OpensThatItemForEditing()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            CreateCards(window, "Pay rent", "Call the bank");

            var card = TabUntil<BacklogCardView>(window, WpfTestHost.Find<RadioButton>(window, "Nav.Backlog"));
            var expected = ((BacklogCardViewModel)card.DataContext).Id;

            WpfTestHost.PressKey(card, Key.Enter);
            WpfTestHost.DoIdle();

            var page = dashboard.ActivePage as ItemPageViewModel;
            Assert.IsNotNull(page, "Enter on the focused card opened an ITEM PAGE");
            Assert.AreEqual(expected, page.Id, "the ITEM of the focused card");
            Assert.IsFalse(page.IsReadOnly, "a BACKLOG ITEM opens for editing");
        });
    }

    // UI-07 adjacency edge: Enter on the focused Status button of a BACKLOG card toggles the Status only; the ITEM does not open.
    [TestMethod, TestCategory("Wpf")]
    public void Backlog_EnterOnTheStatusButton_TogglesTheStatusOnly()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            CreateCards(window, "Pay rent");
            var card = WpfTestHost.Find<BacklogCardView>(window, "Backlog.Card");
            var viewModel = (BacklogCardViewModel)card.DataContext;
            Assert.IsFalse(viewModel.IsScheduled, "a new ITEM is OPEN");
            var toggle = WpfTestHost.Find<Button>(card, "Card.Toggle");
            toggle.Focus();
            WpfTestHost.DoEvents();

            WpfTestHost.PressKey(toggle, Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsNotInstanceOfType<ItemPageViewModel>(dashboard.ActivePage, "the ITEM did not open");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"), "still on the BACKLOG");
            var after = (BacklogCardViewModel)WpfTestHost.Find<BacklogCardView>(window, "Backlog.Card").DataContext;
            Assert.IsTrue(after.IsScheduled, "Enter on the Status button toggled the Status");
        });
    }

    // D-08: Enter is the card's activation key, like Enter on a button, not a registry shortcut: the two open actions name the
    // key in their trigger text (ui-ux-specs 2.3 and 2.5 write-back). Only the BACKLOG one has a shortcut as well, Ctrl+Enter.
    [TestMethod, TestCategory("Unit")]
    public void OpenActions_NameEnterOnTheFocusedCard_AndOnlyTheBacklogOneHasAShortcut()
    {
        foreach (var action in new[] { ActionRegistry.BacklogOpenEditItem, ActionRegistry.ArchiveOpenItem })
        {
            StringAssert.Contains(action.Trigger, "Double-click on the card body", $"{action.Id} keeps the double-click");
            StringAssert.Contains(action.Trigger, "also Enter on the focused card", $"{action.Id} names Enter on the focused card");
        }

        CollectionAssert.AreEqual(CtrlEnterOnly, ActionRegistry.BacklogOpenEditItem.Shortcuts.ToArray());
        Assert.AreEqual(0, ActionRegistry.ArchiveOpenItem.Shortcuts.Count, "Archive.OpenItem has no shortcut");
    }

    // Backlog.OpenEditItem, Ctrl+Enter: it opens the selected card's ITEM for editing.
    [TestMethod, TestCategory("Wpf")]
    public void Backlog_CtrlEnterOnTheSelectedCard_OpensThatItemForEditing()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            CreateCards(window, "Pay rent", "Call the bank");

            var card = TabUntil<BacklogCardView>(window, WpfTestHost.Find<RadioButton>(window, "Nav.Backlog"));
            var expected = ((BacklogCardViewModel)card.DataContext).Id;

            WpfTestHost.PressControlKey(card, Key.Enter);
            WpfTestHost.DoIdle();

            var page = dashboard.ActivePage as ItemPageViewModel;
            Assert.IsNotNull(page, "Ctrl+Enter opened an ITEM PAGE");
            Assert.AreEqual(expected, page.Id, "the ITEM of the selected card");
            Assert.IsFalse(page.IsReadOnly, "a BACKLOG ITEM opens for editing");
        });
    }

    // The card of a focused button is the selected card: Ctrl+Enter opens its ITEM and the button is not clicked.
    [TestMethod, TestCategory("Wpf")]
    [DataRow("Card.Toggle")]
    [DataRow("Card.ArchiveDelete")]
    public void Backlog_CtrlEnterOnACardButton_OpensTheItem_AndDoesNotClickTheButton(string buttonId)
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            CreateCards(window, "Pay rent");
            var card = WpfTestHost.Find<BacklogCardView>(window, "Backlog.Card");
            var viewModel = (BacklogCardViewModel)card.DataContext;
            var button = WpfTestHost.Find<Button>(card, buttonId);
            button.Focus();
            WpfTestHost.DoEvents();

            WpfTestHost.PressControlKey(button, Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsInstanceOfType<ItemPageViewModel>(dashboard.ActivePage, "the ITEM opened");
            Assert.IsNull(dashboard.Dialogs.Current, "Archive/Delete was not clicked");
            Assert.IsFalse(viewModel.IsScheduled, "the Status was not toggled");
        });
    }

    // Ctrl+Enter opens on the BACKLOG and saves and closes on the ITEM PAGE: a held key must not flip between the two.
    [TestMethod, TestCategory("Wpf")]
    public void CtrlEnter_ActsOncePerKeyPress_OnTheCardAndOnTheItemPage()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            CreateCards(window, "Pay rent");
            var card = WpfTestHost.Find<BacklogCardView>(window, "Backlog.Card");
            card.Focus();
            WpfTestHost.DoEvents();

            WpfTestHost.PressControlKey(card, Key.Enter, isRepeat: true);
            WpfTestHost.DoIdle();
            Assert.IsInstanceOfType<BacklogPageViewModel>(dashboard.ActivePage, "a repeat on a card opens nothing");

            WpfTestHost.PressControlKey(card, Key.Enter);
            WpfTestHost.DoIdle();
            Assert.IsInstanceOfType<ItemPageViewModel>(dashboard.ActivePage, "the press opened the ITEM");

            WpfTestHost.PressControlKey(window, Key.Enter, isRepeat: true);
            WpfTestHost.DoIdle();
            Assert.IsInstanceOfType<ItemPageViewModel>(dashboard.ActivePage, "the held key does not close the page it opened");

            WpfTestHost.PressControlKey(window, Key.Enter);
            WpfTestHost.DoIdle();
            Assert.IsInstanceOfType<BacklogPageViewModel>(dashboard.ActivePage, "the next press saves and closes");

            var restored = WpfTestHost.Find<BacklogCardView>(window, "Backlog.Card");
            Assert.AreSame(restored, FocusManager.GetFocusedElement(window), "the card is selected again");
            WpfTestHost.PressControlKey(restored, Key.Enter, isRepeat: true);
            WpfTestHost.DoIdle();
            Assert.IsInstanceOfType<BacklogPageViewModel>(dashboard.ActivePage, "the held key does not reopen the ITEM");
        });
    }

    // ui-ux-specs 1.10: Ctrl+Enter on an ARCHIVE card does nothing.
    [TestMethod, TestCategory("Wpf")]
    public void Archive_CtrlEnterOnAFocusedCard_DoesNothing()
    {
        MainWindowHost.Run((window, provider) =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            ShowArchiveWith(window, provider, "Filed taxes");
            var card = TabUntil<ArchiveCardView>(window, WpfTestHost.Find<RadioButton>(window, "Nav.Archive"));

            WpfTestHost.PressControlKey(card, Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsInstanceOfType<ArchivePageViewModel>(dashboard.ActivePage, "the ITEM did not open");
            Assert.IsNull(dashboard.Dialogs.Current, "and nothing was asked");
        });
    }

    // ITEMs through the real Create flow (Ctrl+N command, Title, Enter), each closed back to the BACKLOG with Esc.
    private static void CreateCards(MainWindow window, params string[] titles)
    {
        foreach (var title in titles)
        {
            CreateAndOpen(window, title);
            WpfTestHost.PressKey(window, Key.Escape);
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"), $"back on the BACKLOG after creating '{title}'");
        }
    }

    // Archived ITEMs straight into the store (ArchivedDate newest first, in the given order), then the ARCHIVE PAGE through
    // Dashboard.ShowArchive: the command of Ctrl+2.
    private static ArchivePageViewModel ShowArchiveWith(MainWindow window, IServiceProvider provider, params string[] titles)
    {
        var today = DateOnly.FromDateTime(provider.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);
        var repository = provider.GetRequiredService<ItemRepository>();
        for (var i = 0; i < titles.Length; i++)
        {
            var item = Item.Create(titles[i], "", today.AddDays(-30));
            item.Status = ItemStatus.Archived;
            item.ArchivedDate = today.AddDays(-1 - i);
            repository.Insert(item);
        }

        var dashboard = (DashboardViewModel)window.DataContext;
        dashboard.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].Execute(null);
        WpfTestHost.DoIdle();
        var archive = (ArchivePageViewModel)dashboard.ActivePage!;
        Assert.AreEqual(titles.Length, archive.Items.Count, "one card per archived ITEM");
        return archive;
    }

    // Focuses the start element and presses Tab (MoveFocus Next, the logic of the Tab key) until an element of type T has focus.
    private static T TabUntil<T>(MainWindow window, UIElement start)
        where T : UIElement
    {
        start.Focus();
        WpfTestHost.DoEvents();
        Assert.AreSame(start, FocusManager.GetFocusedElement(window), "the walk starts on the given element");

        var visited = new List<string>();
        for (var step = 0; step < 40; step++)
        {
            var focused = (UIElement)FocusManager.GetFocusedElement(window);
            focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            WpfTestHost.DoEvents();
            var now = FocusManager.GetFocusedElement(window);
            if (now is T match)
            {
                return match;
            }

            visited.Add(now is DependencyObject node ? $"{now.GetType().Name}[{AutomationProperties.GetAutomationId(node)}]" : "<nothing>");
        }

        Assert.Fail($"Tab never reached a {typeof(T).Name}: {string.Join(" > ", visited)}");
        return null!;
    }

    private static KeyBinding WindowBindingFor(Window window, Key key, ModifierKeys modifiers)
    {
        var matches = window.InputBindings.OfType<KeyBinding>()
            .Where(binding => binding.Key == key && binding.Modifiers == modifiers)
            .ToList();
        Assert.AreEqual(1, matches.Count, $"exactly one window binding for {modifiers}+{key}");
        return matches[0];
    }
}
