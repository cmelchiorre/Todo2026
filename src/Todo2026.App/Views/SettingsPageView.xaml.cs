using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views;

public partial class SettingsPageView : UserControl
{
    private readonly List<KeyBinding> _dataPathBindings = [];

    public SettingsPageView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    // Enter in the Data Path field comes from the Settings.ChangeDataPath row of the registry (DC-10), never from XAML. The
    // view may be kept while its page is replaced (a reload shows a new SETTINGS page in the same template), so the bindings
    // follow the current view model only.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        foreach (var binding in _dataPathBindings)
        {
            DataPathBox.InputBindings.Remove(binding);
        }

        _dataPathBindings.Clear();

        if (e.NewValue is SettingsPageViewModel current)
        {
            foreach (var binding in ActionKeyBindings.CreateScoped(ActionRegistry.SettingsChangeDataPath, current.ChangeDataPathCommand))
            {
                DataPathBox.InputBindings.Add(binding);
                _dataPathBindings.Add(binding);
            }
        }
    }
}
