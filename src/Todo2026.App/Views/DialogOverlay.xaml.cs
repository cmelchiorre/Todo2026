using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Todo2026.App.Views;

// Renders the open dialog over a scrim. Besides drawing, it owns the focus rules of a modal dialog (D-08, P2-06):
// the element that had focus is remembered when the dialog opens and gets it back when the dialog closes.
public partial class DialogOverlay : UserControl
{
    public static readonly DependencyProperty FallbackFocusTargetProperty = DependencyProperty.Register(
        nameof(FallbackFocusTarget),
        typeof(UIElement),
        typeof(DialogOverlay));

    private UIElement? _remembered;

    public DialogOverlay()
    {
        InitializeComponent();
        IsVisibleChanged += OnIsVisibleChanged;
    }

    // Where focus goes when the remembered element is gone: the first focusable element inside this element.
    public UIElement? FallbackFocusTarget
    {
        get => (UIElement?)GetValue(FallbackFocusTargetProperty);
        set => SetValue(FallbackFocusTargetProperty, value);
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if ((bool)e.NewValue)
        {
            // Keyboard focus when the window is active, logical focus otherwise (an inactive window has no keyboard focus).
            var focused = Keyboard.FocusedElement as UIElement
                ?? (Window.GetWindow(this) is { } window ? FocusManager.GetFocusedElement(window) as UIElement : null);

            // Only a real control that the USER can reach by Tab invoked the dialog; a shortcut pressed with nothing
            // focused (or with the window itself focused) has no invoking element (ui-ux-specs §1.11).
            _remembered = focused is Control control and not Window && control.Focusable && KeyboardNavigation.GetIsTabStop(control)
                ? control
                : null;

            // A modal dialog ends any mouse gesture still running behind it. A grip Thumb whose capture is taken cancels
            // its own drag, which the reorder controller handles as a cancel with no move.
            if (Mouse.Captured is DependencyObject captured && !IsInsideThis(captured))
            {
                Mouse.Capture(null);
            }

            return;
        }

        var target = _remembered;
        _remembered = null;

        // One restore, deferred to ContextIdle: it runs after every Normal and Background operation, so the invoking
        // command's continuation (the page behind may be replaced, Create opens the ITEM PAGE) and the CanExecute update
        // that re-enables its button have already run. No retry loop.
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () => RestoreFocus(target));
    }

    private bool IsInsideThis(DependencyObject element)
    {
        for (var current = element; current is not null; current = ParentOf(current))
        {
            if (ReferenceEquals(current, this))
            {
                return true;
            }
        }

        return false;
    }

    // Visual parent for visuals, logical parent for the rest (a content element has no visual parent).
    private static DependencyObject? ParentOf(DependencyObject node) =>
        (node is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : null)
        ?? LogicalTreeHelper.GetParent(node);

    private void RestoreFocus(UIElement? target)
    {
        // Another dialog opened meanwhile: it sets its own initial focus, and nothing may take focus behind it.
        if (IsVisible)
        {
            return;
        }

        // An invoker that is still disabled now (an Undo button after the last step was undone, say) is skipped,
        // not waited for: focus must never be left nowhere.
        if (target is FrameworkElement { IsLoaded: true, IsVisible: true, Focusable: true, IsEnabled: true } element)
        {
            element.Focus();
            return;
        }

        FallbackFocusTarget?.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }
}
