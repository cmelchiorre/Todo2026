using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.Views;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The reusable date selector in a Popup over a real window (CONTEXT D-07 spike, ITEM-08, ITEM-22). Every test runs in a real
// window: a Popup content lives in its own HWND, so mouse capture, focus, Esc routing and UI Automation are the real ones.
// Assertions use logical focus and IsKeyboardFocusWithin, never the real pointer (STATE.md: desktop-dependent tests flake).
[TestClass]
public sealed class DateSelectorViewTests
{
    private static readonly DateTime DisplayMonth = new(2026, 11, 15);

    [TestMethod, TestCategory("Wpf")]
    public void PickingADay_ReportsItOnce_TheHostClosesThePopup_FocusReturnsToTheAnchor()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector();

            rig.Popup.IsOpen = true;
            WpfTestHost.DoIdle();

            // Spike (a): the test host finds the calendar through the open popup.
            var calendar = WpfTestHost.Find<Calendar>(rig.Window, "DateSelector.Calendar");
            // Spike (d), opening: focus moved inside the popup.
            Assert.IsTrue(rig.Selector.IsKeyboardFocusWithin, "keyboard focus is inside the selector once the popup is open");

            // Spike (b): a day chosen by UI Automation Invoke is reported exactly once, and the host closes the popup.
            WpfTestHost.RaiseClick(DayButton(calendar, new DateTime(2026, 11, 20)));
            WpfTestHost.DoIdle();

            CollectionAssert.AreEqual(new[] { new DateOnly(2026, 11, 20) }, rig.Picks);
            Assert.IsFalse(rig.Popup.IsOpen, "the host closed the popup from PickCommand");
            // Spike (d), closing: focus is back on the anchor.
            Assert.AreSame(rig.Anchor, FocusManager.GetFocusedElement(rig.Window), "focus returns to the anchor");
            // Spike (c): the window-level Esc binding did not run.
            Assert.AreEqual(0, rig.EscapeCount);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void EscInsideThePopup_ClosesOnlyThePopup()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector();

            rig.Popup.IsOpen = true;
            WpfTestHost.DoIdle();
            var inside = (IInputElement)Keyboard.FocusedElement;
            Assert.IsTrue(rig.Selector.IsKeyboardFocusWithin, "the key goes to an element inside the popup");

            WpfTestHost.PressKey(inside, Key.Escape);
            WpfTestHost.DoIdle();

            Assert.IsFalse(rig.Popup.IsOpen, "the first Esc closed the popup");
            Assert.AreEqual(0, rig.EscapeCount, "the window-level Esc binding did not run");
            Assert.AreSame(rig.Anchor, FocusManager.GetFocusedElement(rig.Window), "focus returns to the anchor");
        });
    }

    // A window with an anchor Button and a Popup holding a DateSelectorView in the raised panel, plus a window-level Esc binding
    // that counts how often it runs (the stand-in of EditItem.Close).
    private static Rig ShowAnchoredSelector()
    {
        var anchor = new Button { Content = "Anchor" };
        AutomationProperties.SetAutomationId(anchor, "Test.Anchor");

        var picks = new List<DateOnly>();
        var selector = new DateSelectorView { DisplayDate = DisplayMonth };
        var popup = new Popup
        {
            PlacementTarget = anchor,
            Placement = PlacementMode.Bottom,
            StaysOpen = false,
            AllowsTransparency = true,
            Child = new Border { Style = (Style)Application.Current.FindResource("Style.Popup.Panel"), Child = selector },
        };
        PopupKeyboard.SetIsEnabled(popup, true);
        selector.PickCommand = new RelayCommand<DateOnly>(date =>
        {
            picks.Add(date);
            popup.IsOpen = false;
        });

        var panel = new StackPanel();
        panel.Children.Add(anchor);
        panel.Children.Add(popup);

        var window = WpfTestHost.Show(panel);
        var rig = new Rig(window, anchor, popup, selector, picks);
        window.InputBindings.Add(new KeyBinding(new RelayCommand(() => rig.EscapeCount++), ActionKeyBindings.ParseGesture("Esc")));
        return rig;
    }

    // The button of one day of the displayed month (a CalendarDayButton carries its date as DataContext).
    private static Button DayButton(Calendar calendar, DateTime date)
    {
        var found = new List<Button>();
        CollectDayButtons(calendar, date.Date, found);
        Assert.AreEqual(1, found.Count, $"exactly one day button for {date:yyyy-MM-dd}");
        return found[0];
    }

    private static void CollectDayButtons(DependencyObject node, DateTime date, List<Button> found)
    {
        if (node is CalendarDayButton { DataContext: DateTime day } button && day.Date == date)
        {
            found.Add(button);
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            CollectDayButtons(VisualTreeHelper.GetChild(node, i), date, found);
        }
    }

    private sealed class Rig(Window window, Button anchor, Popup popup, DateSelectorView selector, List<DateOnly> picks) : IDisposable
    {
        public Window Window { get; } = window;

        public Button Anchor { get; } = anchor;

        public Popup Popup { get; } = popup;

        public DateSelectorView Selector { get; } = selector;

        public List<DateOnly> Picks { get; } = picks;

        public int EscapeCount { get; set; }

        public void Dispose()
        {
            Popup.IsOpen = false;
            Window.Close();
        }
    }
}
