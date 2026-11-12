using System.IO;
using System.Windows.Input;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class ActionKeyBindingsTests
{
    private static DashboardViewModel Dashboard() =>
        new(
            ActionRegistry.Dashboard.Select(a => new NavigationEntry(a, "Icon.Backlog", "Nav." + a.Id, true, null))
                .ToList(),
            ActionRegistry.DashboardShowBacklog.Id);

    [STATestMethod, TestCategory("Wpf")]
    public void CreatesCtrlDigitBindings_ForTheThreeDashboardActions()
    {
        var viewModel = Dashboard();

        var bindings = ActionKeyBindings.Create(ActionRegistry.Dashboard, viewModel.CommandsByActionId);

        Assert.AreEqual(3, bindings.Count);
        var expected = new[] { Key.D1, Key.D2, Key.D3 };
        for (var i = 0; i < 3; i++)
        {
            var gesture = (KeyGesture)bindings[i].Gesture;
            Assert.AreEqual(expected[i], gesture.Key);
            Assert.AreEqual(ModifierKeys.Control, gesture.Modifiers);
            Assert.AreSame(viewModel.CommandsByActionId[ActionRegistry.Dashboard[i].Id], bindings[i].Command);
        }
    }

    [STATestMethod, TestCategory("Wpf")]
    public void MissingCommand_ThrowsNamingTheAction()
    {
        var dashboard = Dashboard();
        var commands = ActionRegistry.Dashboard.ToDictionary(a => a.Id, a => dashboard.CommandsByActionId[a.Id], StringComparer.Ordinal);

        var error = Assert.ThrowsExactly<InvalidOperationException>(() => ActionKeyBindings.Create(ActionRegistry.WindowLevel, commands));

        StringAssert.Contains(error.Message, "Backlog.CreateItem");
    }

    [TestMethod, TestCategory("Unit")]
    public void ParseGesture_MapsEscToEscape()
    {
        var gesture = ActionKeyBindings.ParseGesture("Esc");

        Assert.AreEqual(Key.Escape, gesture.Key);
        Assert.AreEqual(ModifierKeys.None, gesture.Modifiers);
        Assert.AreEqual(Key.Enter, ActionKeyBindings.ParseGesture("Enter").Key);
        var ctrlN = ActionKeyBindings.ParseGesture("Ctrl+N");
        Assert.AreEqual(Key.N, ctrlN.Key);
        Assert.AreEqual(ModifierKeys.Control, ctrlN.Modifiers);
    }

    [TestMethod, TestCategory("Unit")]
    public void EveryRegisteredShortcut_Parses()
    {
        foreach (var action in ActionRegistry.All)
        {
            foreach (var shortcut in action.Shortcuts)
            {
                var gesture = ActionKeyBindings.ParseGesture(shortcut);
                Assert.IsNotNull(gesture, $"{action.Id}: {shortcut}");
            }
        }
    }

    [STATestMethod, TestCategory("Wpf")]
    public void CreateItem_IsBoundToCtrlN_WithExactlyControl()
    {
        var dashboard = Dashboard();
        var commands = new Dictionary<string, ICommand>(dashboard.CommandsByActionId, StringComparer.Ordinal);

        var proxy = commands.GetValueOrDefault("Backlog.CreateItem");
        Assert.IsNotNull(proxy, "the DASHBOARD provides the Backlog.CreateItem command");

        var bindings = ActionKeyBindings.Create(ActionRegistry.WindowLevel, commands);

        var createItem = bindings
            .Where(binding => ReferenceEquals(binding.Command, proxy))
            .Select(binding => (KeyGesture)binding.Gesture)
            .Single();
        Assert.AreEqual(Key.N, createItem.Key);
        Assert.AreEqual(ModifierKeys.Control, createItem.Modifiers);
        Assert.IsFalse(
            bindings.Select(binding => (KeyGesture)binding.Gesture)
                .Any(gesture => gesture.Key == Key.N && gesture.Modifiers != ModifierKeys.Control),
            "Ctrl+Shift+N has no binding");
    }

    [STATestMethod, TestCategory("Wpf")]
    public void WindowLevel_BindsCtrlZ_CtrlY_AndCtrlShiftZ_ToTheSessionHistoryCommands()
    {
        var dashboard = Dashboard();
        var bindings = ActionKeyBindings.Create(ActionRegistry.WindowLevel, dashboard.CommandsByActionId);

        var undo = bindings
            .Where(binding => ReferenceEquals(binding.Command, dashboard.SessionHistory.UndoCommand))
            .Select(binding => (KeyGesture)binding.Gesture)
            .ToList();
        var redo = bindings
            .Where(binding => ReferenceEquals(binding.Command, dashboard.SessionHistory.RedoCommand))
            .Select(binding => (KeyGesture)binding.Gesture)
            .ToList();

        Assert.AreEqual(1, undo.Count);
        Assert.AreEqual(Key.Z, undo[0].Key);
        Assert.AreEqual(ModifierKeys.Control, undo[0].Modifiers);
        Assert.AreEqual(2, redo.Count);
        Assert.IsTrue(redo.Any(gesture => gesture.Key == Key.Y && gesture.Modifiers == ModifierKeys.Control), "Ctrl+Y");
        Assert.IsTrue(
            redo.Any(gesture => gesture.Key == Key.Z && gesture.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)),
            "Ctrl+Shift+Z");
    }

    [TestMethod, TestCategory("Unit")]
    public void NoXamlFile_DeclaresAKeyBinding()
    {
        foreach (var path in XamlScan.AppXamlFiles())
        {
            // Shortcuts come from the registry only. A MouseBinding is a pointer gesture (Backlog.OpenEditItem is a
            // double-click on the card body), not a shortcut, so an InputBindings block may hold MouseBindings and nothing else.
            var offenders = XamlScan.Load(path).Descendants()
                .Where(element => element.Name.LocalName == "KeyBinding"
                    || (element.Name.LocalName.EndsWith(".InputBindings", StringComparison.Ordinal)
                        && element.Elements().Any(child => child.Name.LocalName != "MouseBinding")))
                .ToList();
            Assert.AreEqual(0, offenders.Count, $"{Path.GetFileName(path)} declares key bindings by hand (DC-10)");
        }
    }
}
