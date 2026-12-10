using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.Views.Dialogs;

// The Help dialog. Esc closes it (a key a dialog rule assigns needs no registry row), and so does Ctrl+H again.
public partial class HelpDialogView : UserControl
{
    private readonly List<KeyBinding> _bindings = [];

    public HelpDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    // The template is applied after the content is assigned, so focus waits for input priority (as in the other dialogs).
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => CloseButton.Focus());

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        foreach (var binding in _bindings)
        {
            InputBindings.Remove(binding);
        }

        _bindings.Clear();
        if (e.NewValue is not HelpDialogViewModel viewModel)
        {
            return;
        }

        _bindings.Add(new KeyBinding(viewModel.CancelCommand, ActionKeyBindings.ParseGesture("Esc")));
        _bindings.Add(new KeyBinding(viewModel.CloseCommand, ActionKeyBindings.ParseGesture("Ctrl+H")));
        foreach (var binding in _bindings)
        {
            InputBindings.Add(binding);
        }
    }
}
