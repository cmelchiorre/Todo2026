using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.Views;
using Todo2026.Core.History;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The reusable Undo/Redo control of the page headers (D-15, D-16, D-20).
[TestClass]
public sealed class HistoryButtonsViewTests
{
    [TestMethod, TestCategory("Wpf")]
    public void DisabledButtons_AreMuted_AndShowTheirTooltip()
    {
        WpfTestHost.Run(() =>
        {
            var commands = new SessionHistoryCommands(new ChangeHistory(), new DialogHost(), new NotificationCenter());
            var view = new HistoryButtonsView { DataContext = commands };
            var window = WpfTestHost.Show(view);
            try
            {
                var muted = (double)Application.Current.Resources["Opacity.Muted"];
                var undo = WpfTestHost.Find<Button>(view, "History.Undo");
                var redo = WpfTestHost.Find<Button>(view, "History.Redo");

                Assert.IsFalse(undo.IsEnabled);
                Assert.IsFalse(redo.IsEnabled);
                Assert.AreEqual(muted, EffectiveOpacity(undo), 0.0001);
                Assert.AreEqual(muted, EffectiveOpacity(redo), 0.0001);
                Assert.AreEqual("Nothing to undo", undo.ToolTip);
                Assert.AreEqual("Nothing to redo", redo.ToolTip);
                Assert.IsTrue(ToolTipService.GetShowOnDisabled(undo), "the tooltip shows on a disabled button");
            }
            finally
            {
                window.Close();
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EnabledButton_IsFullyOpaque_AndNamesTheNextStep()
    {
        using var fixture = BacklogFixture.Create(new DateOnly(2026, 11, 10));
        fixture.Service.Create("Pay rent", "");

        WpfTestHost.Run(() =>
        {
            var view = new HistoryButtonsView { DataContext = fixture.SessionHistory };
            var window = WpfTestHost.Show(view);
            try
            {
                var undo = WpfTestHost.Find<Button>(view, "History.Undo");

                Assert.IsTrue(undo.IsEnabled);
                Assert.AreEqual(1.0, EffectiveOpacity(undo), 0.0001);
                Assert.AreEqual("Undo: Create 'Pay rent'", undo.ToolTip);
            }
            finally
            {
                window.Close();
            }
        });
    }

    // The button's own Opacity times that of its template root, which is where the disabled state is drawn.
    private static double EffectiveOpacity(Button button)
    {
        button.ApplyTemplate();
        var root = (UIElement)VisualTreeHelper.GetChild(button, 0);
        return button.Opacity * root.Opacity;
    }
}
