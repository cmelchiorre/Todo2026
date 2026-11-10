using System.Windows;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views;

public partial class MainWindow : Window
{
    public MainWindow(DashboardViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        foreach (var binding in ActionKeyBindings.Create(viewModel.CommandsByActionId))
        {
            InputBindings.Add(binding);
        }
    }
}
