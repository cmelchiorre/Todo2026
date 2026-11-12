using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views.Dialogs;

public partial class CaptureItemDialogView : UserControl
{
    private readonly List<KeyBinding> _titleBindings = [];
    private readonly List<KeyBinding> _dialogBindings = [];

    public CaptureItemDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    // The template is applied after the content is assigned, so focus waits for input priority (D-09: the Title has initial focus).
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => TitleBox.Focus());

    // Enter and Esc come from registry rows (DC-10, P2-05). Enter is bound in the Title field only (§2.3): while Create is
    // disabled the binding still swallows the key, which is the D-09 rule. Esc is bound on the whole dialog.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Remove(TitleBox.InputBindings, _titleBindings);
        Remove(InputBindings, _dialogBindings);

        if (e.NewValue is not CaptureItemDialogViewModel viewModel)
        {
            return;
        }

        Add(TitleBox.InputBindings, _titleBindings, ActionKeyBindings.CreateScoped(ActionRegistry.BacklogCreateItemConfirm, viewModel.CreateCommand));
        Add(InputBindings, _dialogBindings, ActionKeyBindings.CreateScoped(ActionRegistry.BacklogCreateItemCancel, viewModel.CancelCommand));
    }

    private static void Remove(InputBindingCollection target, List<KeyBinding> added)
    {
        foreach (var binding in added)
        {
            target.Remove(binding);
        }

        added.Clear();
    }

    private static void Add(InputBindingCollection target, List<KeyBinding> added, IReadOnlyList<KeyBinding> bindings)
    {
        foreach (var binding in bindings)
        {
            target.Add(binding);
            added.Add(binding);
        }
    }
}
