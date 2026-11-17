using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Todo2026.App.Views;

// Keyboard behaviour of a Popup anchored to a top-bar control (D-07, view logic only):
//  - on open, keyboard focus moves into the popup content (a DateSelectorView focuses its selected day; any other content
//    takes the first focusable element);
//  - the first Esc inside the popup closes only the popup: the event is marked handled in PreviewKeyDown, so the window-level
//    "EditItem.Close" Esc binding never runs (research Pitfall 6, threat T-3-05);
//  - on close, keyboard focus goes back to the anchor (PlacementTarget) unless the USER has already moved it somewhere in the
//    window by clicking another control.
public static class PopupKeyboard
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(PopupKeyboard), new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(Popup popup) => (bool)popup.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Popup popup, bool value) => popup.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not Popup popup)
        {
            return;
        }

        popup.Opened -= OnOpened;
        popup.Closed -= OnClosed;
        popup.PreviewKeyDown -= OnPreviewKeyDown;
        if (e.NewValue is true)
        {
            popup.Opened += OnOpened;
            popup.Closed += OnClosed;
            popup.PreviewKeyDown += OnPreviewKeyDown;
        }
    }

    private static void OnOpened(object? sender, EventArgs e)
    {
        var popup = (Popup)sender!;

        // The Child can be replaced between openings, so it is subscribed here, not when the property is set. The event of
        // a key pressed inside the popup reaches the Popup through the logical tree as well; both routes are covered.
        if (popup.Child is { } child)
        {
            child.PreviewKeyDown -= OnChildPreviewKeyDown;
            child.PreviewKeyDown += OnChildPreviewKeyDown;
        }

        // The popup content is laid out and its template applied only after this event: focus waits for input priority.
        popup.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => FocusInto(popup));
    }

    private static void FocusInto(Popup popup)
    {
        if (!popup.IsOpen || popup.Child is not { } child)
        {
            return;
        }

        if (FindSelector(child) is { } selector)
        {
            selector.FocusSelection();
            return;
        }

        child.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    private static void OnPreviewKeyDown(object sender, KeyEventArgs e) => CloseOnEscape((Popup)sender, e);

    private static void OnChildPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (((FrameworkElement)sender).Parent is Popup popup)
        {
            CloseOnEscape(popup, e);
        }
    }

    private static void CloseOnEscape(Popup popup, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && popup.IsOpen)
        {
            popup.IsOpen = false;
            e.Handled = true;
        }
    }

    private static void OnClosed(object? sender, EventArgs e)
    {
        var popup = (Popup)sender!;
        if (popup.PlacementTarget is not { } anchor)
        {
            return;
        }

        var content = popup.Child;

        // Deferred past the close: by then the framework has moved focus where the USER's click put it, if it did.
        popup.Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (anchor.IsEnabled && anchor.Focusable && FocusIsLost(Keyboard.FocusedElement, content, anchor))
            {
                anchor.Focus();
            }
        });
    }

    // Focus is "lost" when nothing has it, when it is still on the closed popup's content, or when it is not on any element of the
    // window that holds the anchor (the window itself included).
    private static bool FocusIsLost(IInputElement? focused, UIElement? content, UIElement anchor)
    {
        if (focused is not DependencyObject element)
        {
            return true;
        }

        if (content is not null && (ReferenceEquals(content, element) || IsLogicalDescendant(element, content)))
        {
            return true;
        }

        var window = Window.GetWindow(anchor);
        return element is Window || (window is not null && !IsLogicalDescendant(element, window));
    }

    // Walks up the logical tree, and through the visual tree where an element comes out of a template (its logical parent is null).
    private static bool IsLogicalDescendant(DependencyObject element, DependencyObject ancestor)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }

            current = LogicalTreeHelper.GetParent(current) ?? (current is Visual ? VisualTreeHelper.GetParent(current) : null);
        }

        return false;
    }

    private static DateSelectorView? FindSelector(DependencyObject node)
    {
        if (node is DateSelectorView selector)
        {
            return selector;
        }

        foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
        {
            if (FindSelector(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
