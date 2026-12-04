using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.Views.Dialogs;

// The managed-files dialog of Delete ITEM (Delete or Archive ITEM 3a.2).
public partial class DeleteItemFilesDialogView : UserControl
{
    private KeyBinding? _escapeBinding;

    public DeleteItemFilesDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    // "Delete ITEM only", the choice that keeps the files, has the initial focus, so a reflex Enter never deletes a file; Cancel
    // has it where the view model asks (FocusCancelFirst). The
    // template is applied after the content is assigned, so focus waits for input priority (as in the other dialogs).
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            () => (DataContext is DeleteItemFilesDialogViewModel { FocusCancelFirst: true } ? CancelButton : ItemOnlyButton).Focus());

    // Esc is Cancel (3a.5). Like the Remove LINK dialog, the binding is dialog-local (ui-ux-specs 1.16: a key a dialog rule assigns
    // needs no Action Registry row) and removed again when the data context changes.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_escapeBinding is not null)
        {
            InputBindings.Remove(_escapeBinding);
            _escapeBinding = null;
        }

        if (e.NewValue is not DeleteItemFilesDialogViewModel viewModel)
        {
            return;
        }

        _escapeBinding = new KeyBinding(viewModel.CancelCommand, ActionKeyBindings.ParseGesture("Esc"));
        InputBindings.Add(_escapeBinding);
    }
}
