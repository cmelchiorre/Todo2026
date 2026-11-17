using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Todo2026.App.Views;

// A restyled Calendar plus a "Clear" button (ITEM-08, D-07). The selector is host-independent: a Popup, an inline panel or a
// dialog owns when it opens and closes, and reacts to PickCommand (a DateOnly) and ClearCommand. It never decides anything
// by itself: a date is reported only by a click on a day, Enter or Space, never by an arrow key or a selection change.
public partial class DateSelectorView : UserControl
{
    public static readonly DependencyProperty SelectedDateProperty = DependencyProperty.Register(
        nameof(SelectedDate), typeof(DateTime?), typeof(DateSelectorView), new PropertyMetadata(null));

    public static readonly DependencyProperty DisplayDateProperty = DependencyProperty.Register(
        nameof(DisplayDate), typeof(DateTime), typeof(DateSelectorView), new PropertyMetadata(DateTime.Today));

    public static readonly DependencyProperty IsClearVisibleProperty = DependencyProperty.Register(
        nameof(IsClearVisible), typeof(bool), typeof(DateSelectorView), new PropertyMetadata(false));

    public static readonly DependencyProperty PickCommandProperty = DependencyProperty.Register(
        nameof(PickCommand), typeof(ICommand), typeof(DateSelectorView), new PropertyMetadata(null));

    public static readonly DependencyProperty ClearCommandProperty = DependencyProperty.Register(
        nameof(ClearCommand), typeof(ICommand), typeof(DateSelectorView), new PropertyMetadata(null));

    public DateSelectorView()
    {
        InitializeComponent();
        IsVisibleChanged += OnIsVisibleChanged;

        // handledEventsToo: the Calendar marks the day button's Click as handled once it has updated its own selection.
        AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(OnClick), handledEventsToo: true);

        // Enter and Space report the day the keyboard is on. Arrow keys are left to the Calendar: they only move.
        PickerCalendar.PreviewKeyDown += OnCalendarPreviewKeyDown;
    }

    // The date the selector shows as the selection each time it opens (D-02: the ITEM PAGE binds the DRAFT Deadline).
    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    // The month shown when there is no selection.
    public DateTime DisplayDate
    {
        get => (DateTime)GetValue(DisplayDateProperty);
        set => SetValue(DisplayDateProperty, value);
    }

    public bool IsClearVisible
    {
        get => (bool)GetValue(IsClearVisibleProperty);
        set => SetValue(IsClearVisibleProperty, value);
    }

    // Executed with the chosen day as a DateOnly parameter, after the click has completed.
    public ICommand? PickCommand
    {
        get => (ICommand?)GetValue(PickCommandProperty);
        set => SetValue(PickCommandProperty, value);
    }

    public ICommand? ClearCommand
    {
        get => (ICommand?)GetValue(ClearCommandProperty);
        set => SetValue(ClearCommandProperty, value);
    }

    // Puts keyboard focus on the day button of the selection, else of today, else of the month's first day. Called by the host
    // when it opens (PopupKeyboard); the selector never moves focus by itself, so the two cannot race.
    public void FocusSelection()
    {
        PickerCalendar.ApplyTemplate();
        PickerCalendar.UpdateLayout();

        var buttons = DayButtons().Where(button => !button.IsInactive).ToList();
        var target = PickerCalendar.SelectedDate is { } selected
            ? buttons.FirstOrDefault(button => button.DataContext is DateTime date && date.Date == selected.Date)
            : null;
        target ??= buttons.FirstOrDefault(button => button.IsToday);
        target ??= buttons.FirstOrDefault(button => button.DataContext is DateTime date && date.Date == PickerCalendar.DisplayDate.Date);
        target ??= buttons.FirstOrDefault();
        target?.Focus();
    }

    // D-02: whatever the arrows or the month buttons did before, a reopened selector shows what it is given.
    private void Sync()
    {
        PickerCalendar.DisplayMode = CalendarMode.Month;
        PickerCalendar.SelectedDate = SelectedDate;
        PickerCalendar.DisplayDate = SelectedDate ?? DisplayDate;
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            Sync();
        }
    }

    private void OnClick(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is CalendarDayButton { DataContext: DateTime date })
        {
            Commit(date);
        }
    }

    // Handled here, once, on key down: the framework would otherwise commit Enter through its own Click and Space only on key up, so
    // the two keys would not behave alike, and a held key would report the day over and over before the host could close.
    private void OnCalendarPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Space) || Keyboard.Modifiers != ModifierKeys.None)
        {
            return;
        }

        if (Keyboard.FocusedElement is CalendarDayButton { DataContext: DateTime date })
        {
            e.Handled = true;
            if (!e.IsRepeat)
            {
                Commit(date);
            }
        }
    }

    // The host closes its popup from PickCommand, so the command runs after the click that chose the day has completed
    // (research Pitfall 4): closing a popup in the middle of its own click can leave the mouse captured by the Calendar.
    private void Commit(DateTime date)
    {
        if (Mouse.Captured is DependencyObject captured && (ReferenceEquals(captured, PickerCalendar) || PickerCalendar.IsAncestorOf(captured)))
        {
            Mouse.Capture(null);
        }

        var parameter = DateOnly.FromDateTime(date);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (PickCommand is { } command && command.CanExecute(parameter))
            {
                command.Execute(parameter);
            }
        });
    }

    private IEnumerable<CalendarDayButton> DayButtons()
    {
        var pending = new Stack<DependencyObject>();
        pending.Push(PickerCalendar);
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
}
