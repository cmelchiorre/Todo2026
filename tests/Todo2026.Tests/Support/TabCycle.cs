using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.Views;

namespace Todo2026.Tests.Support;

// The Tab walk shared by TabStopTests and KeyboardAuditTests (D-29, UI-07): MoveFocus(Next) runs the same KeyboardNavigation logic
// as the Tab key, so the walk visits what a Tab press visits, in the same order.
internal static class TabCycle
{
    private const int MaxTabSteps = 80;

    // Focuses the start element and presses Tab (MoveFocus Next) until focus is back on it; returns every element visited on the way.
    public static List<DependencyObject?> Walk(Window window, UIElement start)
    {
        start.Focus();
        WpfTestHost.DoEvents();
        Assert.AreSame(start, FocusManager.GetFocusedElement(window), "the cycle starts on the given element");

        var visited = new List<DependencyObject?>();
        for (var step = 0; step < MaxTabSteps; step++)
        {
            var focused = (UIElement)FocusManager.GetFocusedElement(window);
            focused.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            var now = FocusManager.GetFocusedElement(window) as DependencyObject;
            if (ReferenceEquals(now, start))
            {
                return visited;
            }

            visited.Add(now);
        }

        Assert.Fail($"Tab never came back to the start element within {MaxTabSteps} steps: {string.Join(" > ", visited.Select(Describe))}");
        return visited;
    }

    public static void AssertOnlyInteractive(IReadOnlyList<DependencyObject?> visited, string where)
    {
        var offenders = visited.Where(element => !IsInteractiveControl(element)).Select(Describe).ToList();
        Assert.AreEqual(
            0,
            offenders.Count,
            $"{where}: Tab stops that are not interactive controls: {string.Join(", ", offenders)}. Full order: {string.Join(" > ", visited.Select(Describe))}");
    }

    // Real interactive controls only; never a page, host, ScrollViewer, ItemsControl, panel or border. TextBoxBase covers the
    // text fields and the RichTextBox of the Contents editor (the first ITEM PAGE cycle walked, plan 05-15). The one admitted
    // non-control is a card that is the keyboard path to its open action (C-2 option a, USER 2026-11-27; ui-ux-specs 1.10 write-back).
    public static bool IsInteractiveControl(DependencyObject? element) =>
        element is Button or RadioButton or ToggleButton or CheckBox or TextBoxBase || IsAdmittedCard(element);

    // C-2: Enter on the focused card opens its ITEM (Backlog.OpenEditItem for editing, Archive.OpenItem for viewing).
    public static bool IsAdmittedCard(DependencyObject? element) => element is BacklogCardView or ArchiveCardView;

    // The automation ids of a visited list, in order ("" for an element without one).
    public static List<string> Ids(IEnumerable<DependencyObject?> visited) =>
        visited.Select(element => element is null ? "" : AutomationProperties.GetAutomationId(element)).ToList();

    // Every visible element that can take keyboard focus by Tab.
    public static List<FrameworkElement> StopsIn(DependencyObject root)
    {
        var stops = new List<FrameworkElement>();
        Collect(root, stops);
        return stops;
    }

    private static void Collect(DependencyObject node, List<FrameworkElement> stops)
    {
        if (node is FrameworkElement { IsVisible: true, Focusable: true } element && KeyboardNavigation.GetIsTabStop(element))
        {
            stops.Add(element);
        }

        if (node is not Visual and not System.Windows.Media.Media3D.Visual3D)
        {
            return;
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            Collect(VisualTreeHelper.GetChild(node, i), stops);
        }

        // The content of an open Popup lives in its own window, not under the Popup in the visual tree (the rule of WpfTestHost).
        if (node is Popup { IsOpen: true, Child: { } popupContent })
        {
            Collect(popupContent, stops);
        }
    }

    // True when the element would draw the framework's own (dotted) focus rectangle on keyboard focus: its FocusVisualStyle
    // is set, and it is not one of the project's focus-visual styles. The framework default is not a single object: the
    // property default and the Windows theme styles of Button, RadioButton and the like each carry their own dotted style.
    public static bool HasTheDefaultFocusVisual(FrameworkElement element) =>
        element.FocusVisualStyle is { } style && !ProjectFocusVisualStyles.Value.Contains(style);

    // The styles the project names as its own focus visuals: keyed "Style.FocusVisual.*" anywhere in the application resources.
    private static readonly Lazy<HashSet<Style>> ProjectFocusVisualStyles = new(() =>
    {
        var found = new HashSet<Style>();
        CollectFocusVisualStyles(Application.Current.Resources, found);
        return found;
    });

    private static void CollectFocusVisualStyles(ResourceDictionary dictionary, HashSet<Style> found)
    {
        foreach (var merged in dictionary.MergedDictionaries)
        {
            CollectFocusVisualStyles(merged, found);
        }

        foreach (System.Collections.DictionaryEntry entry in dictionary)
        {
            if (entry is { Key: string key, Value: Style style } && key.StartsWith("Style.FocusVisual.", StringComparison.Ordinal))
            {
                found.Add(style);
            }
        }
    }

    public static string Describe(DependencyObject? element)
    {
        if (element is null)
        {
            return "<nothing>";
        }

        var id = AutomationProperties.GetAutomationId(element);
        var focusVisual = element is FrameworkElement frameworkElement
            ? (frameworkElement.FocusVisualStyle is null ? "null" : HasTheDefaultFocusVisual(frameworkElement) ? "DEFAULT" : "project")
            : "n/a";
        return $"{element.GetType().Name}[id='{id}', focusVisual={focusVisual}]";
    }
}
