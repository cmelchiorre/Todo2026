using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The dialog host is modal (D-08): it traps focus, restores it, blocks the mouse and silences the window shortcuts.
// These tests run in-process; a real keyboard and mouse are covered by the human check and by the plan 02-08 smoke.
[TestClass]
public sealed class DialogOverlayTests
{
    [TestMethod, TestCategory("Wpf")]
    public void Tab_StaysInsideTheDialogPanel()
    {
        MainWindowHost.Run(window =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            var overlay = WpfTestHost.Find<UserControl>(window, "Dialog.Overlay");
            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Focus();
            WpfTestHost.DoEvents();

            for (var step = 0; step < 6; step++)
            {
                var focused = (UIElement)FocusManager.GetFocusedElement(window);
                focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                var now = FocusManager.GetFocusedElement(window) as DependencyObject;
                Assert.IsNotNull(now, $"step {step}");
                Assert.IsTrue(IsInside(now, overlay), $"focus left the dialog at step {step}: {now}");
            }

            for (var step = 0; step < 6; step++)
            {
                var focused = (UIElement)FocusManager.GetFocusedElement(window);
                focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Down));
                Assert.IsTrue(IsInside((DependencyObject)FocusManager.GetFocusedElement(window), overlay), $"arrow step {step}");
            }
        });
    }

    // UAT gap 1: Tab visits only the dialog's controls, never the panel or the element that hosts the dialog view.
    [TestMethod, TestCategory("Wpf")]
    public void TabWithATitle_CyclesTitleDescriptionCancelCreate()
    {
        MainWindowHost.Run(window =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "Pay rent";
            title.Focus();
            WpfTestHost.DoEvents();

            AssertTabOrder(window, "Capture.Description", "Capture.Cancel", "Capture.Create", "Capture.Title");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TabWithABlankTitle_SkipsTheDisabledCreate()
    {
        MainWindowHost.Run(window =>
        {
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "";
            title.Focus();
            WpfTestHost.DoEvents();

            AssertTabOrder(window, "Capture.Description", "Capture.Cancel", "Capture.Title");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ArchiveDialog_TabCyclesCancelDeleteArchive()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            _ = dashboard.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("Pay rent"));
            WpfTestHost.DoEvents();

            WpfTestHost.Find<Button>(window, "ArchiveDialog.Archive").Focus();
            WpfTestHost.DoEvents();

            AssertTabOrder(window, "ArchiveDialog.Cancel", "ArchiveDialog.Delete", "ArchiveDialog.Archive");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Focus_ReturnsToTheNewItemButton_AfterCancel()
    {
        MainWindowHost.Run(window =>
        {
            var newItem = WpfTestHost.Find<Button>(window, "Backlog.NewItem");
            newItem.Focus();
            WpfTestHost.DoEvents();

            WpfTestHost.Click(newItem);
            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Cancel"));
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.AreSame(newItem, FocusManager.GetFocusedElement(window), "logical focus is back on New item");
            if (window.IsActive)
            {
                Assert.IsTrue(newItem.IsKeyboardFocused, "keyboard focus is back on New item");
            }
        });
    }

    // UAT gap 2, real command timing: the invoker's async command finishes at Background priority after the dialog closed,
    // so the invoker is still disabled when the dialog closes. Focus must still come back to it, not to the first control.
    [TestMethod, TestCategory("Wpf")]
    public void Focus_ReturnsToTheInvoker_WhenItsAsyncCommandFinishesAfterTheDialogClosed()
    {
        WpfTestHost.Run(() =>
        {
            var host = new DialogHost();
            var first = new Button { Content = "First" };
            var invoker = new Button { Content = "Invoker" };
            invoker.Command = new AsyncRelayCommand(async () =>
            {
                _ = await host.ShowAsync(new CaptureItemDialogViewModel());
                await Dispatcher.Yield(DispatcherPriority.Background);
            });
            var page = new Border { Child = new StackPanel { Children = { first, invoker } } };
            var overlay = new DialogOverlay { DataContext = host, FallbackFocusTarget = page };
            var window = WpfTestHost.Show(new Grid { Children = { page, overlay } });
            try
            {
                invoker.Focus();
                WpfTestHost.DoEvents();

                WpfTestHost.Click(invoker);
                Assert.IsNotNull(host.Current, "the dialog is open");
                Assert.IsFalse(invoker.IsEnabled, "the invoker is disabled while its command runs");
                host.Current.CancelCommand.Execute(null);
                WpfTestHost.DoIdle();

                Assert.IsNull(host.Current);
                Assert.IsTrue(invoker.IsEnabled, "the command finished");
                Assert.AreSame(invoker, FocusManager.GetFocusedElement(window), "focus is back on the invoker, not on the first control");
                if (window.IsActive)
                {
                    Assert.IsTrue(invoker.IsKeyboardFocused);
                }
            }
            finally
            {
                window.Close();
            }
        });
    }

    // Review WR-03: a modal dialog ends any mouse gesture still running behind it. A grip Thumb whose capture is taken
    // cancels its own drag; the precondition (the capture can be taken in this host) is itself asserted, never skipped.
    [TestMethod, TestCategory("Wpf")]
    public void OpeningADialog_ReleasesAMouseCaptureHeldBehindIt()
    {
        WpfTestHost.Run(() =>
        {
            var host = new DialogHost();
            var holder = new Button { Content = "Holder" };
            var page = new Grid { Children = { holder } };
            var overlay = new DialogOverlay { DataContext = host, FallbackFocusTarget = page };
            var window = WpfTestHost.Show(new Grid { Children = { page, overlay } });
            try
            {
                Assert.IsTrue(holder.CaptureMouse(), "precondition: the capture can be taken in this host");
                Assert.AreSame(holder, Mouse.Captured, "precondition: the holder has the capture");

                _ = host.ShowAsync(new CaptureItemDialogViewModel());
                WpfTestHost.DoEvents();

                Assert.IsTrue(host.IsOpen);
                Assert.IsNull(Mouse.Captured, "the dialog released the capture held behind it");

                host.Current!.CancelCommand.Execute(null);
                WpfTestHost.DoIdle();
            }
            finally
            {
                window.Close();
            }
        });
    }

    // BKLG-17: a shortcut pressed with nothing focused has no invoking element; Esc then lands on the first control
    // of the page (New item while the history is empty), never on the page host.
    [TestMethod, TestCategory("Wpf")]
    public void CtrlNWithNothingFocused_EscFocusesTheFirstControlOfThePage()
    {
        MainWindowHost.Run(window =>
        {
            Keyboard.ClearFocus();
            FocusManager.SetFocusedElement(window, null);
            WpfTestHost.DoEvents();

            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId[ActionRegistry.BacklogCreateItem.Id].Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));

            WpfTestHost.PressKey(WpfTestHost.Find<TextBox>(window, "Capture.Title"), Key.Escape);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            var newItem = WpfTestHost.Find<Button>(window, "Backlog.NewItem");
            Assert.AreSame(newItem, FocusManager.GetFocusedElement(window), $"focus is on New item: {FocusManager.GetFocusedElement(window)}");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Focus_ReturnsToNewItem_AfterTwoOpenCancelRounds()
    {
        MainWindowHost.Run(window =>
        {
            var newItem = WpfTestHost.Find<Button>(window, "Backlog.NewItem");
            for (var round = 1; round <= 2; round++)
            {
                Foreground.Ensure(window);
                newItem.Focus();
                WpfTestHost.DoEvents();
                WpfTestHost.Click(newItem);
                Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"), $"round {round}: the dialog is open");

                Foreground.Ensure(window);
                WpfTestHost.PressKey(WpfTestHost.Find<TextBox>(window, "Capture.Title"), Key.Escape);
                WpfTestHost.DoIdle();

                Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), $"round {round}");
                Assert.AreSame(newItem, FocusManager.GetFocusedElement(window), $"round {round}: focus is back on New item");
            }
        });
    }

    // The restore is dropped when a dialog is open again: focus never moves to a control behind a dialog.
    [TestMethod, TestCategory("Wpf")]
    public void ANewDialogOpenedBeforeTheRestore_KeepsItsInitialFocus()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var newItem = WpfTestHost.Find<Button>(window, "Backlog.NewItem");
            Foreground.Ensure(window);
            newItem.Focus();
            WpfTestHost.DoEvents();
            WpfTestHost.Click(newItem);
            Foreground.Ensure(window);
            WpfTestHost.PressKey(WpfTestHost.Find<TextBox>(window, "Capture.Title"), Key.Escape);

            _ = dashboard.Dialogs.ShowAsync(new ArchiveDeleteDialogViewModel("x"));
            WpfTestHost.DoEvents();
            WpfTestHost.DoIdle();

            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));
            var archive = WpfTestHost.Find<Button>(window, "ArchiveDialog.Archive");
            Assert.AreSame(archive, FocusManager.GetFocusedElement(window), $"the new dialog keeps its initial focus: {FocusManager.GetFocusedElement(window)}");
        });
    }

    // Create closes the BACKLOG page (the invoker is unloaded with it): the restore falls back to the first control of the
    // ITEM PAGE, its Close button.
    [TestMethod, TestCategory("Wpf")]
    public void EnterCreate_FocusLandsOnTheItemPageClose()
    {
        MainWindowHost.Run(window =>
        {
            var newItem = WpfTestHost.Find<Button>(window, "Backlog.NewItem");
            newItem.Focus();
            WpfTestHost.DoEvents();
            WpfTestHost.Click(newItem);

            var title = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            title.Text = "Pay rent";
            WpfTestHost.PressKey(title, Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), $"overlay={WpfTestHost.Exists(window, "Dialog.Overlay")} backlog={WpfTestHost.Exists(window, "Page.Backlog")} card={WpfTestHost.Exists(window, "Backlog.Card")}");
            var close = WpfTestHost.Find<Button>(window, "ItemPage.Close");
            Assert.AreSame(close, FocusManager.GetFocusedElement(window), $"focus is on the ITEM PAGE Close: {FocusManager.GetFocusedElement(window)}");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Focus_FallsBackToThePage_WhenTheInvokerIsGone()
    {
        MainWindowHost.Run(window =>
        {
            var page = WpfTestHost.Find<UserControl>(window, "Page.Backlog");
            var host = (Grid)page.Content;
            var temporary = new Button { Content = "Temporary" };
            host.Children.Add(temporary);
            WpfTestHost.DoEvents();
            temporary.Focus();
            WpfTestHost.DoEvents();

            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId[ActionRegistry.BacklogCreateItem.Id].Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));

            host.Children.Remove(temporary);
            WpfTestHost.DoEvents();
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Cancel"));
            WpfTestHost.DoIdle();

            var focused = FocusManager.GetFocusedElement(window) as DependencyObject;
            Assert.IsNotNull(focused, "something has focus");
            Assert.IsTrue(HasAncestorNamed(focused, "PagePanel"), $"focus is inside the page panel: {focused}");
            Assert.IsInstanceOfType<Button>(focused, $"the first focusable control of the page, never a container: {focused}");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Scrim_CoversTheMenu()
    {
        MainWindowHost.Run(window =>
        {
            var navigation = WpfTestHost.Find<RadioButton>(window, "Nav.Backlog");
            var beforeDialog = HitAtCentre(window, navigation);
            Assert.IsTrue(IsInside(beforeDialog!, navigation), "without a dialog the menu entry is hit: " + Chain(beforeDialog));

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            var overlay = WpfTestHost.Find<UserControl>(window, "Dialog.Overlay");

            var hit = HitAtCentre(window, navigation);
            Assert.IsNotNull(hit);
            Assert.IsTrue(IsInside(hit, overlay), $"the scrim absorbs the click over the menu: {hit}");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void WindowShortcuts_CannotExecute_WhileADialogIsOpen()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var ids = ActionRegistry.Dashboard.Select(a => a.Id).Append(ActionRegistry.BacklogCreateItem.Id).ToArray();
            foreach (var id in ids)
            {
                Assert.IsTrue(dashboard.CommandsByActionId[id].CanExecute(null), $"{id} before");
            }

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Backlog.NewItem"));
            foreach (var id in ids)
            {
                Assert.IsFalse(dashboard.CommandsByActionId[id].CanExecute(null), $"{id} while the dialog is open");
            }

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Capture.Cancel"));
            foreach (var id in ids)
            {
                Assert.IsTrue(dashboard.CommandsByActionId[id].CanExecute(null), $"{id} after Cancel");
            }
        });
    }

    // MoveFocus(Next) runs the same KeyboardNavigation logic as the Tab key. Every step must land on an element with
    // the expected automation id; a ContentControl with an empty id is the container stop of UAT gap 1.
    private static void AssertTabOrder(Window window, params string[] expectedIds)
    {
        for (var step = 0; step < expectedIds.Length; step++)
        {
            var focused = (UIElement)FocusManager.GetFocusedElement(window);
            focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            var now = FocusManager.GetFocusedElement(window) as DependencyObject;
            Assert.IsNotNull(now, $"step {step}: nothing has focus");
            var id = AutomationProperties.GetAutomationId(now);
            Assert.AreEqual(expectedIds[step], id, $"step {step}: focus is on {now.GetType().Name} with id '{id}'");
        }
    }

    private static DependencyObject? HitAtCentre(Window window, FrameworkElement target)
    {
        window.UpdateLayout();
        var centre = target.TranslatePoint(new Point(target.ActualWidth / 2, target.ActualHeight / 2), window);

        // InputHitTest honours Visibility and IsHitTestVisible like the mouse does; VisualTreeHelper.HitTest does not.
        return window.InputHitTest(centre) as DependencyObject;
    }

    private static string Chain(DependencyObject? node)
    {
        var parts = new List<string>();
        for (var current = node; current is not null; current = GetParent(current))
        {
            parts.Add(current.GetType().Name);
        }

        return string.Join(" < ", parts);
    }

    private static bool IsInside(DependencyObject node, DependencyObject ancestor)
    {
        for (var current = node; current is not null; current = GetParent(current))
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAncestorNamed(DependencyObject node, string name)
    {
        for (var current = node; current is not null; current = GetParent(current))
        {
            if (current is FrameworkElement { Name: var elementName } && elementName == name)
            {
                return true;
            }
        }

        return false;
    }

    // Visual parent for visuals; logical parent for the rest (a focused TextBox content element, for instance).
    private static DependencyObject? GetParent(DependencyObject node) =>
        (node is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : null)
        ?? LogicalTreeHelper.GetParent(node);
}
