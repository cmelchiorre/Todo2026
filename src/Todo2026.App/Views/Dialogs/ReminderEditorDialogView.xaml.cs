using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.Views.Dialogs;

public partial class ReminderEditorDialogView : UserControl
{
    private readonly List<KeyBinding> _dialogBindings = [];
    private readonly List<KeyBinding> _intervalBindings = [];

    public ReminderEditorDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;

        // A Calendar keeps the mouse captured after a click on a day, which swallows the next click on another control (the
        // "Set reminder" button, for one). The click has been handled when the mouse button goes up, so the capture goes too.
        DateCalendar.PreviewMouseUp += (_, _) =>
        {
            if (Mouse.Captured is CalendarItem)
            {
                Mouse.Capture(null);
            }
        };
    }

    // D-06: the initial focus is in the calendar. The Calendar itself is not focusable (the day buttons carry the focus and the
    // one indicator), so the day of the selection, else today, else the first day of the shown month takes it. The template is
    // applied after the content is assigned, so focus waits for input priority.
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, FocusCalendarDay);

    private void FocusCalendarDay()
    {
        DateCalendar.ApplyTemplate();
        DateCalendar.UpdateLayout();

        var buttons = DayButtons().Where(button => !button.IsInactive).ToList();
        var target = DateCalendar.SelectedDate is { } selected
            ? buttons.FirstOrDefault(button => button.DataContext is DateTime date && date.Date == selected.Date)
            : null;
        target ??= buttons.FirstOrDefault(button => button.IsToday);
        target ??= buttons.FirstOrDefault(button => button.DataContext is DateTime date && date.Date == DateCalendar.DisplayDate.Date);
        target ??= buttons.FirstOrDefault();
        target?.Focus();
    }

    private IEnumerable<CalendarDayButton> DayButtons()
    {
        var pending = new Stack<DependencyObject>();
        pending.Push(DateCalendar);
        while (pending.Count > 0)
        {
            var node = pending.Pop();
            if (node is CalendarDayButton button)
            {
                yield return button;
            }

            for (var i = VisualTreeHelper.GetChildrenCount(node) - 1; i >= 0; i--)
            {
                pending.Push(VisualTreeHelper.GetChild(node, i));
            }
        }
    }

    // D-06: Esc cancels (bound on the whole dialog) and Enter in the interval field confirms. These keys belong to this
    // dialog's view and need no Action Registry row (ui-ux-specs 2.1 Rules). While "Set reminder" is disabled the Enter
    // binding still swallows the key: the editor rejects the confirmation and stays open (use case 3a, 3b).
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Remove(InputBindings, _dialogBindings);
        Remove(IntervalBox.InputBindings, _intervalBindings);

        if (e.NewValue is not ReminderEditorDialogViewModel viewModel)
        {
            return;
        }

        Add(InputBindings, _dialogBindings, new KeyBinding(viewModel.CancelCommand, ActionKeyBindings.ParseGesture("Esc")));
        Add(IntervalBox.InputBindings, _intervalBindings, new KeyBinding(viewModel.ConfirmCommand, ActionKeyBindings.ParseGesture("Enter")));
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
