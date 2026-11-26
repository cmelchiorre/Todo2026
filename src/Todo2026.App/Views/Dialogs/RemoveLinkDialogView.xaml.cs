using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.Views.Dialogs;

// The three-choice removal of a managed LINK (Remove LINK from ITEM 2a).
public partial class RemoveLinkDialogView : UserControl
{
    private KeyBinding? _escapeBinding;

    public RemoveLinkDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    // "Remove link only", the choice that keeps the file, has the initial focus, so a reflex Enter never stages a deletion. The
    // template is applied after the content is assigned, so focus waits for input priority (as in the other dialogs).
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => RemoveOnlyButton.Focus());

    // Esc is Cancel. Like the confirmation it stands in for, the binding is dialog-local (ui-ux-specs 1.16: a key a dialog rule
    // assigns needs no Action Registry row) and removed again when the data context changes.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_escapeBinding is not null)
        {
            InputBindings.Remove(_escapeBinding);
            _escapeBinding = null;
        }

        if (e.NewValue is not RemoveLinkDialogViewModel viewModel)
        {
            return;
        }

        _escapeBinding = new KeyBinding(viewModel.CancelCommand, ActionKeyBindings.ParseGesture("Esc"));
        InputBindings.Add(_escapeBinding);
    }
}
