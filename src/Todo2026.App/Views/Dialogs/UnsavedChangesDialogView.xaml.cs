using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views.Dialogs;

public partial class UnsavedChangesDialogView : UserControl
{
    private readonly List<KeyBinding> _dialogBindings = [];

    public UnsavedChangesDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    // D-05: Save has the initial focus; with a blank Title Save is disabled and Cancel, the safe choice, has it. Discard never
    // does. The template is applied after the content is assigned, so focus waits for input priority.
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            var saveAvailable = DataContext is UnsavedChangesDialogViewModel { IsSaveAvailable: true };
            (saveAvailable ? SaveButton : CancelButton).Focus();
        });

    // Esc comes from the registry row EditItem.Close:Cancel (surface EditItem.CloseDialog) and cancels (D-05).
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        foreach (var binding in _dialogBindings)
        {
            InputBindings.Remove(binding);
        }

        _dialogBindings.Clear();

        if (e.NewValue is not UnsavedChangesDialogViewModel viewModel)
        {
            return;
        }

        foreach (var binding in ActionKeyBindings.CreateScoped(ActionRegistry.EditItemCloseCancel, viewModel.CancelCommand))
        {
            InputBindings.Add(binding);
            _dialogBindings.Add(binding);
        }
    }
}
