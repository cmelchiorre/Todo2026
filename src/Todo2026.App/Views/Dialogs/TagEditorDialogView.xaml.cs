using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.Views.Dialogs;

public partial class TagEditorDialogView : UserControl
{
    private readonly List<KeyBinding> _dialogBindings = [];
    private readonly List<KeyBinding> _nameBindings = [];
    private readonly List<KeyBinding> _hexBindings = [];

    public TagEditorDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    // The template is applied after the content is assigned, so focus waits for input priority. The name is selected, so
    // typing replaces the current name of an edited TAG.
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        });

    // Esc cancels (bound on the whole dialog) and Enter in either field confirms. These keys belong to this dialog's view and
    // need no Action Registry row (ui-ux-specs 2.1 Rules). While the confirmation is disabled the Enter binding does nothing:
    // the dialog stays open and the message under the fields says why.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Remove(InputBindings, _dialogBindings);
        Remove(NameBox.InputBindings, _nameBindings);
        Remove(HexBox.InputBindings, _hexBindings);

        if (e.NewValue is not TagEditorDialogViewModel viewModel)
        {
            return;
        }

        Add(InputBindings, _dialogBindings, new KeyBinding(viewModel.CancelCommand, ActionKeyBindings.ParseGesture("Esc")));
        Add(NameBox.InputBindings, _nameBindings, new KeyBinding(viewModel.ConfirmCommand, ActionKeyBindings.ParseGesture("Enter")));
        Add(HexBox.InputBindings, _hexBindings, new KeyBinding(viewModel.ConfirmCommand, ActionKeyBindings.ParseGesture("Enter")));
    }

    private static void Remove(InputBindingCollection target, List<KeyBinding> added)
    {
        foreach (var binding in added)
        {
            target.Remove(binding);
        }

        added.Clear();
    }

    private static void Add(InputBindingCollection target, List<KeyBinding> added, KeyBinding binding)
    {
        target.Add(binding);
        added.Add(binding);
    }
}
