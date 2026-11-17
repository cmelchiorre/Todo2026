using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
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
}
