using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Backlog.Filter:Focus and Archive.Filter:Focus (Ctrl+F): one window binding routes to the filter field of the current page.
[TestClass]
public sealed class FilterFocusTests
{
    [TestMethod, TestCategory("Wpf")]
    public void CtrlF_FocusesTheFilterFieldOfTheCurrentPage_AndSelectsItsText()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            var focus = dashboard.CommandsByActionId[ActionRegistry.BacklogFilterFocus.Id];

            AssertFocuses("Backlog.Filter");

            dashboard.CommandsByActionId[ActionRegistry.DashboardShowArchive.Id].Execute(null);
            WpfTestHost.DoIdle();
            AssertFocuses("Archive.FilterField");

            dashboard.CommandsByActionId[ActionRegistry.DashboardShowSetting.Id].Execute(null);
            WpfTestHost.DoIdle();
            Assert.IsFalse(focus.CanExecute(null), "nothing to search on SETTINGS");

            void AssertFocuses(string id)
            {
                var box = WpfTestHost.Find<TextBox>(window, id);
                box.Text = "old words";
                WpfTestHost.DoIdle();
                focus.Execute(null);
                WpfTestHost.DoIdle();

                Assert.AreSame(box, FocusManager.GetFocusedElement(window), id);
                Assert.AreEqual("old words", box.SelectedText, id);
            }
        });
    }
}
