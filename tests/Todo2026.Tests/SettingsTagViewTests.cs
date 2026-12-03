using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The SETTINGS PAGE TAG section and the TAG dialog in the real window: automation ids, Tab order, the Ctrl+N router.
// A real keyboard and mouse are covered by the human check and by the 04-10 smoke scenario.
[TestClass]
public sealed class SettingsTagViewTests
{
    private static readonly string[] OnlyIndigo = ["#2E3A6E"];
    private static readonly string[] OnlyErrands = ["errands"];
    private static readonly string[] OnlyWork = ["work"];

    [TestMethod, TestCategory("Wpf")]
    public void NewTagButton_OpensTheDialog_WithItsControls_AndTheNameFieldFocused()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();

            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));
            var name = WpfTestHost.Find<TextBox>(window, "TagDialog.Name");
            WpfTestHost.Find<TextBox>(window, "TagDialog.Hex");
            WpfTestHost.Find<Button>(window, "TagDialog.Cancel");
            WpfTestHost.Find<Button>(window, "TagDialog.Confirm");
            WpfTestHost.Find<TextBlock>(window, "TagDialog.Heading");
            Assert.AreEqual("New TAG", WpfTestHost.Find<TextBlock>(window, "TagDialog.Heading").Text);
            Assert.AreEqual(TagColors.Palette.Count, SettingsTagListTests.AllWithId(window, "TagDialog.Swatch").Count, "one swatch per palette color");
            Assert.AreSame(name, FocusManager.GetFocusedElement(window), $"the name field has the initial focus: {FocusManager.GetFocusedElement(window)}");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TabInsideTheDialog_VisitsOnlyInteractiveControls_AndTheSwatchRowIsOneStop()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();
            var overlay = WpfTestHost.Find<UserControl>(window, "Dialog.Overlay");
            var name = WpfTestHost.Find<TextBox>(window, "TagDialog.Name");

            // A blank name: Create is disabled and skipped.
            name.Focus();
            WpfTestHost.DoEvents();
            AssertTabOrder(window, overlay, "TagDialog.Swatch", "TagDialog.Hex", "TagDialog.Cancel", "TagDialog.Name");

            name.Text = "errands";
            WpfTestHost.DoEvents();
            name.Focus();
            WpfTestHost.DoEvents();
            AssertTabOrder(window, overlay, "TagDialog.Swatch", "TagDialog.Hex", "TagDialog.Cancel", "TagDialog.Confirm", "TagDialog.Name");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TypingAPaletteColor_ChecksItsSwatch_AndClickingASwatchFillsTheField()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();
            var hex = WpfTestHost.Find<TextBox>(window, "TagDialog.Hex");

            hex.Text = "#2e3a6e";
            WpfTestHost.DoEvents();
            var checkedNow = Swatches(window).Where(swatch => swatch.IsChecked == true).Select(AutomationProperties.GetName).ToList();
            CollectionAssert.AreEqual(OnlyIndigo, checkedNow);

            var lilac = Swatches(window).Single(swatch => AutomationProperties.GetName(swatch) == "#DCC8F0");
            ((ISelectionItemProvider)new RadioButtonAutomationPeer(lilac).GetPattern(PatternInterface.SelectionItem)!).Select();
            WpfTestHost.DoEvents();

            Assert.AreEqual("#DCC8F0", hex.Text);
            Assert.AreEqual(1, Swatches(window).Count(swatch => swatch.IsChecked == true));
            Assert.IsTrue(Swatches(window).Single(swatch => AutomationProperties.GetName(swatch) == "#DCC8F0").IsChecked);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EnterInTheNameField_Confirms_AndTheBadgeAppears()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();
            var name = WpfTestHost.Find<TextBox>(window, "TagDialog.Name");

            name.Text = "errands";
            WpfTestHost.PressKey(name, Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            var badges = SettingsTagListTests.AllWithId(window, "Settings.TagName").OfType<TextBlock>().Select(text => text.Text).ToList();
            CollectionAssert.AreEqual(OnlyErrands, badges);
        });
    }

    // ui-ux-specs 1.11 (U6): Enter on a color swatch confirms like Enter in a field.
    [TestMethod, TestCategory("Wpf")]
    public void EnterOnASwatch_Confirms_AndTheBadgeAppears()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();
            WpfTestHost.Find<TextBox>(window, "TagDialog.Name").Text = "errands";

            WpfTestHost.PressKey(Swatches(window)[0], Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            var badges = SettingsTagListTests.AllWithId(window, "Settings.TagName").OfType<TextBlock>().Select(text => text.Text).ToList();
            CollectionAssert.AreEqual(OnlyErrands, badges);
        });
    }

    // DI-03: the arrow keys move the focus without choosing, so Enter chooses the focused swatch before it confirms. The name
    // stays blank here to keep the dialog open and the choice observable.
    [TestMethod, TestCategory("Wpf")]
    public void EnterOnAnUnchosenSwatch_ChoosesIt()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();
            var other = Swatches(window).First(swatch => swatch.IsChecked != true);

            WpfTestHost.PressKey(other, Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsTrue(other.IsChecked);
            Assert.AreEqual(AutomationProperties.GetName(other), WpfTestHost.Find<TextBox>(window, "TagDialog.Hex").Text);
        });
    }

    // WR-05 (ui-ux-specs, TAG dialog): with a name typed, Enter on a swatch that is not chosen creates the TAG in that color. The
    // keyboard audit of the smoke script checks the same with real keys; this test guards it in every verification.
    [TestMethod, TestCategory("Wpf")]
    public void EnterOnAnUnchosenSwatch_CreatesTheTagInThatColor()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();
            WpfTestHost.Find<TextBox>(window, "TagDialog.Name").Text = "errands";
            var other = Swatches(window).First(swatch => swatch.IsChecked != true);
            var color = AutomationProperties.GetName(other);

            WpfTestHost.PressKey(other, Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            var badge = SettingsTagListTests.AllWithId(window, "Settings.TagName").Single();
            Assert.AreEqual(color, AutomationProperties.GetItemStatus(badge));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EnterOnASwatch_WhileTheNameIsBlank_KeepsTheDialogOpen()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();

            WpfTestHost.PressKey(Swatches(window)[0], Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.AreEqual(0, SettingsTagListTests.AllWithId(window, "Settings.TagName").Count);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EnterInTheNameField_WhileBlank_KeepsTheDialogOpen()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();

            WpfTestHost.PressKey(WpfTestHost.Find<TextBox>(window, "TagDialog.Name"), Key.Enter);
            WpfTestHost.DoIdle();

            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.AreEqual(0, SettingsTagListTests.AllWithId(window, "Settings.TagName").Count);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EscInTheDialog_CancelsAndWritesNothing()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();
            var name = WpfTestHost.Find<TextBox>(window, "TagDialog.Name");
            name.Text = "errands";

            WpfTestHost.PressKey(name, Key.Escape);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.AreEqual(0, SettingsTagListTests.AllWithId(window, "Settings.TagName").Count);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheDialogMessage_NamesWhyConfirmIsDisabled()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.NewTag"));
            WpfTestHost.DoIdle();

            WpfTestHost.Find<TextBox>(window, "TagDialog.Name").Text = "a b";
            WpfTestHost.DoEvents();

            Assert.IsTrue(WpfTestHost.Exists(window, "TagDialog.Message"));
            Assert.AreEqual("Spaces are not allowed.", WpfTestHost.Find<TextBlock>(window, "TagDialog.Message").Text);
            Assert.IsFalse(WpfTestHost.Find<Button>(window, "TagDialog.Confirm").IsEnabled);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void CtrlN_OnTheSettingsPage_OpensTheTagDialog_AndOnTheBacklogTheCaptureDialog()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var createItem = dashboard.CommandsByActionId[ActionRegistry.BacklogCreateItem.Id];

            Assert.IsInstanceOfType<BacklogPageViewModel>(dashboard.ActivePage);
            createItem.Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsInstanceOfType<CaptureItemDialogViewModel>(dashboard.Dialogs.Current, "the BACKLOG PAGE opens the capture dialog");
            Assert.IsFalse(createItem.CanExecute(null), "nothing behind an open dialog");
            dashboard.Dialogs.Current!.CancelCommand.Execute(null);
            WpfTestHost.DoIdle();

            OpenSettings(window);
            Assert.IsTrue(createItem.CanExecute(null));
            createItem.Execute(null);
            WpfTestHost.DoEvents();
            Assert.IsInstanceOfType<TagEditorDialogViewModel>(dashboard.Dialogs.Current, "the SETTINGS PAGE opens the TAG dialog");
            Assert.IsFalse(createItem.CanExecute(null), "nothing behind an open dialog");
            createItem.Execute(null);
            Assert.IsInstanceOfType<TagEditorDialogViewModel>(dashboard.Dialogs.Current, "a second Ctrl+N changes nothing");
            dashboard.Dialogs.Current!.CancelCommand.Execute(null);
            WpfTestHost.DoIdle();
            Assert.IsTrue(createItem.CanExecute(null), "enabled again after the dialog closed");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EveryBadge_OffersAPencil_NamingItsTag()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            var dashboard = (DashboardViewModel)window.DataContext;
            var page = (SettingsPageViewModel)dashboard.ActivePage!;
            _ = page.NewTagCommand.ExecuteAsync(null);
            ((TagEditorDialogViewModel)dashboard.Dialogs.Current!).Name = "work";
            ((TagEditorDialogViewModel)dashboard.Dialogs.Current!).ConfirmCommand.Execute(null);
            WpfTestHost.DoIdle();

            var pencil = WpfTestHost.Find<Button>(window, "Settings.EditTag");
            Assert.AreEqual("Edit TAG 'work'", AutomationProperties.GetName(pencil));

            WpfTestHost.Click(pencil);
            WpfTestHost.DoIdle();
            Assert.IsInstanceOfType<TagEditorDialogViewModel>(dashboard.Dialogs.Current);
            Assert.AreEqual("work", WpfTestHost.Find<TextBox>(window, "TagDialog.Name").Text, "the dialog is prefilled");
            Assert.AreEqual("Edit TAG", WpfTestHost.Find<TextBlock>(window, "TagDialog.Heading").Text);
            dashboard.Dialogs.Current!.CancelCommand.Execute(null);
            WpfTestHost.DoIdle();
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheCrossOnABadge_DeletesAnUncarriedTagAtOnce_AndTheHeaderUndoBringsItBack()
    {
        MainWindowHost.Run(window =>
        {
            OpenSettings(window);
            CreateTag(window, "work");

            var cross = WpfTestHost.Find<Button>(window, "Settings.DeleteTag");
            Assert.AreEqual("Delete TAG 'work'", AutomationProperties.GetName(cross));
            WpfTestHost.Click(cross);
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "no question when no active ITEM carries the TAG");
            Assert.AreEqual(0, SettingsTagListTests.AllWithId(window, "Settings.TagName").Count);
            Assert.IsTrue(WpfTestHost.Exists(window, "Settings.TagsEmpty"));

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "History.Undo"));
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"), "Undo of a deletion restores a TAG: nothing to ask");
            var names = SettingsTagListTests.AllWithId(window, "Settings.TagName").OfType<TextBlock>().Select(text => text.Text).ToList();
            CollectionAssert.AreEqual(OnlyWork, names);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheCrossOnACarriedTag_AsksFirst_AndCancelChangesNothing()
    {
        MainWindowHost.Run((window, provider) =>
        {
            OpenSettings(window);
            CreateTag(window, "work");
            var carrier = Item.Create("Pay rent", "", new DateOnly(2026, 11, 20));
            carrier.Tags = ["work"];
            provider.GetRequiredService<ItemRepository>().Insert(carrier);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "Settings.DeleteTag"));
            WpfTestHost.DoIdle();

            Assert.IsTrue(WpfTestHost.Exists(window, "Dialog.Overlay"));
            Assert.AreEqual("Delete TAG?", WpfTestHost.Find<TextBlock>(window, "ConfirmDialog.Heading").Text);
            StringAssert.Contains(WpfTestHost.Find<TextBlock>(window, "ConfirmDialog.Message").Text, "removed from 1 ITEM on the BACKLOG");
            Assert.AreEqual("Delete", (string)WpfTestHost.Find<Button>(window, "ConfirmDialog.Confirm").Content);

            WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ConfirmDialog.Cancel"));
            WpfTestHost.DoIdle();

            Assert.IsFalse(WpfTestHost.Exists(window, "Dialog.Overlay"));
            var names = SettingsTagListTests.AllWithId(window, "Settings.TagName").OfType<TextBlock>().Select(text => text.Text).ToList();
            CollectionAssert.AreEqual(OnlyWork, names, "Cancel changes nothing");
            CollectionAssert.AreEqual(OnlyWork, provider.GetRequiredService<ItemRepository>().FindById(carrier.Id)!.Tags.ToArray());
        });
    }

    private static void CreateTag(MainWindow window, string name)
    {
        var dashboard = (DashboardViewModel)window.DataContext;
        var page = (SettingsPageViewModel)dashboard.ActivePage!;
        _ = page.NewTagCommand.ExecuteAsync(null);
        var dialog = (TagEditorDialogViewModel)dashboard.Dialogs.Current!;
        dialog.Name = name;
        dialog.ConfirmCommand.Execute(null);
        WpfTestHost.DoIdle();
    }

    private static void OpenSettings(MainWindow window)
    {
        var dashboard = (DashboardViewModel)window.DataContext;
        dashboard.CommandsByActionId[ActionRegistry.DashboardShowSetting.Id].Execute(null);
        WpfTestHost.DoEvents();
        Assert.IsTrue(WpfTestHost.Exists(window, "Page.Settings"));
    }

    private static List<RadioButton> Swatches(Window window) =>
        [.. SettingsTagListTests.AllWithId(window, "TagDialog.Swatch").OfType<RadioButton>()];

    // MoveFocus(Next) runs the same KeyboardNavigation logic as the Tab key. Every step must stay inside the dialog, land on an
    // interactive control and have the expected automation id.
    private static void AssertTabOrder(Window window, UserControl overlay, params string[] expectedIds)
    {
        for (var step = 0; step < expectedIds.Length; step++)
        {
            var focused = (UIElement)FocusManager.GetFocusedElement(window);
            focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            var now = FocusManager.GetFocusedElement(window) as DependencyObject;
            Assert.IsNotNull(now, $"step {step}: nothing has focus");
            Assert.IsTrue(IsInside(now, overlay), $"step {step}: focus left the dialog: {now}");
            Assert.IsTrue(now is TextBox or RadioButton or ButtonBase, $"step {step}: {now.GetType().Name} is not an interactive control");
            Assert.AreEqual(expectedIds[step], AutomationProperties.GetAutomationId(now), $"step {step}: focus is on {now.GetType().Name}");
        }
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

    private static DependencyObject? GetParent(DependencyObject node) =>
        (node is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D ? System.Windows.Media.VisualTreeHelper.GetParent(node) : null)
        ?? LogicalTreeHelper.GetParent(node);
}
