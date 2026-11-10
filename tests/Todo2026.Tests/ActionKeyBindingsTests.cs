using System.Windows.Input;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

namespace Todo2026.Tests;

[TestClass]
public sealed class ActionKeyBindingsTests
{
    private static DashboardViewModel Dashboard() =>
        new(
            ActionRegistry.All.Select(a => new NavigationEntry(a, "Icon.Backlog", "Nav." + a.Id, true, null))
                .ToList(),
            ActionRegistry.DashboardShowBacklog.Id);

    [STATestMethod, TestCategory("Wpf")]
    public void CreatesCtrlDigitBindings_ForTheThreeDashboardActions()
    {
        var viewModel = Dashboard();

        var bindings = ActionKeyBindings.Create(viewModel.CommandsByActionId);

        Assert.AreEqual(3, bindings.Count);
        var expected = new[] { Key.D1, Key.D2, Key.D3 };
        for (var i = 0; i < 3; i++)
        {
            var gesture = (KeyGesture)bindings[i].Gesture;
            Assert.AreEqual(expected[i], gesture.Key);
            Assert.AreEqual(ModifierKeys.Control, gesture.Modifiers);
            Assert.AreSame(viewModel.CommandsByActionId[ActionRegistry.All[i].Id], bindings[i].Command);
        }
    }

    [STATestMethod, TestCategory("Wpf")]
    public void MissingCommand_ThrowsNamingTheAction()
    {
        var commands = new Dictionary<string, ICommand>(StringComparer.Ordinal)
        {
            [ActionRegistry.DashboardShowBacklog.Id] = Dashboard().CommandsByActionId[ActionRegistry.DashboardShowBacklog.Id],
        };

        var error = Assert.ThrowsExactly<InvalidOperationException>(() => ActionKeyBindings.Create(commands));

        StringAssert.Contains(error.Message, ActionRegistry.DashboardShowArchive.Id);
    }
}
