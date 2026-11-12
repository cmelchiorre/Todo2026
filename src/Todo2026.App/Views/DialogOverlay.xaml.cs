using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
            _remembered = Keyboard.FocusedElement as UIElement
                ?? (Window.GetWindow(this) is { } window ? FocusManager.GetFocusedElement(window) as UIElement : null);
            return;
        }

        var target = _remembered;
        _remembered = null;

        // Deferred: the page behind may still be replaced by the dialog's own continuation (Create opens the ITEM PAGE),
        // and a command bound to the invoker is re-enabled only after that continuation ran.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => RestoreFocus(target, hopsLeft: 3));
    }

    private void RestoreFocus(UIElement? target, int hopsLeft)
    {
        if (target is FrameworkElement { IsLoaded: true, IsVisible: true, Focusable: true } element)
        {
            if (element.IsEnabled)
            {
                element.Focus();
                return;
            }

            // An invoker bound to an async command stays disabled until that command's completion has been dispatched,
            // which happens after the dialog closed: give it a few dispatcher turns before giving up on it.
            if (hopsLeft > 0)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, () => RestoreFocus(target, hopsLeft - 1));
                return;
            }
        }

        FallbackFocusTarget?.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }
}
