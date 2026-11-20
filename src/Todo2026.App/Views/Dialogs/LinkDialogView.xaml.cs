using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.Views.Dialogs;

public partial class LinkDialogView : UserControl
{
    private readonly List<KeyBinding> _dialogBindings = [];
    private readonly List<KeyBinding> _captionBindings = [];
    private readonly List<KeyBinding> _targetBindings = [];

    public LinkDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    // The template is applied after the content is assigned, so focus waits for input priority. A prefilled caption (a selection
    // or an existing link) sends the first focus to the target; with no caption the USER starts at the caption.
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            var target = DataContext is LinkDialogViewModel { FocusTargetFirst: true };
            var box = target ? TargetBox : CaptionBox;
            box.Focus();
            box.SelectAll();
        });

    // Esc cancels (bound on the whole dialog) and Enter in a field confirms when the confirmation is enabled. These keys belong
    // to this dialog's view and need no Action Registry row (ui-ux-specs 2.1 Rules).
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Remove(InputBindings, _dialogBindings);
        Remove(CaptionBox.InputBindings, _captionBindings);
        Remove(TargetBox.InputBindings, _targetBindings);

        if (e.NewValue is not LinkDialogViewModel viewModel)
        {
            return;
        }

        Add(InputBindings, _dialogBindings, new KeyBinding(viewModel.CancelCommand, ActionKeyBindings.ParseGesture("Esc")));
        Add(CaptionBox.InputBindings, _captionBindings, new KeyBinding(viewModel.ConfirmCommand, ActionKeyBindings.ParseGesture("Enter")));
        Add(TargetBox.InputBindings, _targetBindings, new KeyBinding(viewModel.ConfirmCommand, ActionKeyBindings.ParseGesture("Enter")));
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
