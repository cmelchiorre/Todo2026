using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views.Dialogs;

public partial class ArchiveDeleteDialogView : UserControl
{
    private readonly List<KeyBinding> _dialogBindings = [];

    public ArchiveDeleteDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    // D-10: Archive, the reversible choice, has the initial focus. The template is applied after the content is assigned,
    // so focus waits for input priority.
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ArchiveButton.Focus());

    // Esc comes from the registry row and cancels (DC-10, P2-04): dismissal is Esc or the application closing.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        foreach (var binding in _dialogBindings)
        {
            InputBindings.Remove(binding);
        }

        _dialogBindings.Clear();

        if (e.NewValue is not ArchiveDeleteDialogViewModel viewModel)
        {
            return;
        }

        foreach (var binding in ActionKeyBindings.CreateScoped(ActionRegistry.BacklogArchiveOrDeleteCancel, viewModel.CancelCommand))
        {
            InputBindings.Add(binding);
            _dialogBindings.Add(binding);
        }
    }
}
