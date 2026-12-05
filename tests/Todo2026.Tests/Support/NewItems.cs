using System.Windows;
using System.Windows.Controls;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

namespace Todo2026.Tests.Support;

// Create New ITEM through the real window: New item, type the Title, Save. The window stays on the saved ITEM's page.
internal static class NewItems
{
    public static void CreateAndOpen(Window window, string title)
    {
        var dashboard = (DashboardViewModel)window.DataContext;
        dashboard.CommandsByActionId[ActionRegistry.BacklogCreateItem.Id].Execute(null);
        WpfTestHost.DoIdle();
        WpfTestHost.Find<TextBox>(window, "ItemPage.Title").Text = title;
        WpfTestHost.Click(WpfTestHost.Find<Button>(window, "ItemPage.Save"));
        WpfTestHost.DoIdle();
        Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), $"the ITEM PAGE of '{title}' is open");
    }
}
