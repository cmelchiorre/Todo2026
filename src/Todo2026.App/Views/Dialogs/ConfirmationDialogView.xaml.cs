using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.Views.Dialogs;

public partial class ConfirmationDialogView : UserControl
{
    private KeyBinding? _escapeBinding;

    public ConfirmationDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    // ui-ux-specs §2.1 Confirmation: the primary button has the initial focus, except in a confirmation whose safe answer is
    // Cancel (FocusCancelFirst: "Open this file?", Open LINK 3d, D-17), where Cancel has it so a reflex Enter runs nothing. The
    // template is applied after the content is assigned, so focus waits for input priority.
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            var initial = DataContext is ConfirmationDialogViewModel { FocusCancelFirst: true } ? CancelButton : ConfirmButton;
            initial.Focus();
        });

    // The §2.1 Confirmation rule assigns Esc to this dialog (ui-ux-specs 1.16: keys a rule assigns to a dialog are bound
    // in that dialog's view and need no Action Registry row), so the binding is dialog-local and removed again when
    // the data context changes.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_escapeBinding is not null)
        {
            InputBindings.Remove(_escapeBinding);
            _escapeBinding = null;
        }

        if (e.NewValue is not ConfirmationDialogViewModel viewModel)
        {
            return;
        }

        _escapeBinding = new KeyBinding(viewModel.CancelCommand, ActionKeyBindings.ParseGesture("Esc"));
        InputBindings.Add(_escapeBinding);
    }
}
