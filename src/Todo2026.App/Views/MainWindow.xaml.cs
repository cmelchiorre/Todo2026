using System.Windows;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views;

public partial class MainWindow : Window
{
    public MainWindow(DashboardViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        foreach (var binding in ActionKeyBindings.Create(ActionRegistry.WindowLevel, viewModel.CommandsByActionId))
        {
            InputBindings.Add(binding);
        }
    }
}
