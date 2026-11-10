using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.Core.Actions;

namespace Todo2026.App.ViewModels;

// One entry of the DASHBOARD main menu. IsActive is two-way bound to the RadioButton, so a click,
// the keyboard and UI Automation selection all reach the DashboardViewModel the same way.
public sealed partial class NavigationEntry(
    ActionDefinition action,
    string iconKey,
    string automationId,
    bool isEnabled,
    Func<ObservableObject>? createPage) : ObservableObject
{
    public string ActionId => action.Id;

    public string Label => action.Label;

    public string IconKey => iconKey;

    public string AutomationId => automationId;

    public bool IsEnabled => isEnabled;

    public Func<ObservableObject>? CreatePage => createPage;

    [ObservableProperty]
    public partial bool IsActive { get; set; }
}
