using System.Globalization;
using Calendar = System.Windows.Controls.Calendar;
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

    private static readonly CalendarMode[] AllModes = [CalendarMode.Month, CalendarMode.Year, CalendarMode.Decade];

    private static readonly string[] ProjectCalendarStyleKeys = ["Style.Calendar", "Style.CalendarItem", "Style.CalendarDayButton", "Style.CalendarButton"];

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

    // A real mouse release is resolved by position. Every day of the grid must be found under its own center: the hidden year
    // view lies over the month grid and once swallowed the clicks on the days under its cells.
    [TestMethod, TestCategory("Wpf")]
    public void EveryDayOfTheGrid_IsFoundUnderItsOwnCenter()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector();
            Open(rig);
            var calendar = WpfTestHost.Find<Calendar>(rig.Window, "DateSelector.Calendar");

            for (var offset = -3; offset <= 20; offset += 1)
            {
                var date = DisplayMonth.AddDays(offset - 5);
                var day = (CalendarDayButton)DayButton(calendar, date);
                var center = day.TranslatePoint(new Point(day.ActualWidth / 2, day.ActualHeight / 2), calendar);
                Assert.AreSame(day, rig.Selector.DayButtonUnder(center), date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
        });
    }

    // ITEM-08 adjacency / T-3-06: an arrow key only moves within the calendar and reports nothing; Enter or Space reports the day
    // the keyboard is on.
    [TestMethod, TestCategory("Wpf")]
    public void ArrowKeys_ReportNothing_EnterPicksTheKeyboardDay()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector(new DateTime(2026, 11, 20));
            Open(rig);
            Assert.AreEqual(new DateTime(2026, 11, 20), FocusedDay(), "the keyboard starts on the selected day");

            WpfTestHost.PressKey(Focused(), Key.Right);
            WpfTestHost.DoIdle();
            Assert.AreEqual(new DateTime(2026, 11, 21), FocusedDay(), "the arrow moved the keyboard to the next day");
            Assert.AreEqual(0, rig.Picks.Count, "an arrow key reports nothing");
            Assert.IsTrue(rig.Popup.IsOpen, "an arrow key does not close the popup");

            WpfTestHost.PressKey(Focused(), Key.Enter);
            WpfTestHost.DoIdle();
            CollectionAssert.AreEqual(new[] { new DateOnly(2026, 11, 21) }, rig.Picks, "Enter reports the day the keyboard is on, once");
            Assert.IsFalse(rig.Popup.IsOpen);

            // The same with Space on the next opening (the selection given to the selector is still the 20th).
            Open(rig);
            Assert.AreEqual(new DateTime(2026, 11, 20), FocusedDay(), "reopened on the given selection");
            WpfTestHost.PressKey(Focused(), Key.Left);
            WpfTestHost.DoIdle();
            Assert.AreEqual(1, rig.Picks.Count, "the arrow reported nothing");
            WpfTestHost.PressKey(Focused(), Key.Space);
            WpfTestHost.DoIdle();
            CollectionAssert.AreEqual(new[] { new DateOnly(2026, 11, 21), new DateOnly(2026, 11, 19) }, rig.Picks, "Space reports the day the keyboard is on, once");
        });
    }

    // Research Pitfall 5: the Calendar raises no selection change for the day that is already selected; a click on it still reports it.
    [TestMethod, TestCategory("Wpf")]
    public void ClickOnTheSelectedDay_StillReportsIt()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector(new DateTime(2026, 11, 20));
            Open(rig);
            var calendar = WpfTestHost.Find<Calendar>(rig.Window, "DateSelector.Calendar");

            WpfTestHost.RaiseClick(DayButton(calendar, new DateTime(2026, 11, 20)));
            WpfTestHost.DoIdle();

            CollectionAssert.AreEqual(new[] { new DateOnly(2026, 11, 20) }, rig.Picks);
        });
    }

    // F1 (Phase 3 smoke): a real mouse click on a day is a press and a release on the same day button. The Calendar captures the
    // mouse on press, so the Click event is not raised for the day; the decision is taken from the press and the release.
    [TestMethod, TestCategory("Wpf")]
    public void MouseClickOnADay_PicksIt_ButAPressAndReleaseOnDifferentDaysPicksNothing()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector(new DateTime(2026, 11, 20));
            Open(rig);
            var calendar = WpfTestHost.Find<Calendar>(rig.Window, "DateSelector.Calendar");
            var day = (CalendarDayButton)DayButton(calendar, new DateTime(2026, 11, 24));
            var other = (CalendarDayButton)DayButton(calendar, new DateTime(2026, 11, 25));

            rig.Selector.ReportMouseClick(pressed: other, released: day);
            WpfTestHost.DoIdle();
            Assert.AreEqual(0, rig.Picks.Count, "a press on one day and a release on another picks nothing");
            Assert.IsTrue(rig.Popup.IsOpen);

            rig.Selector.ReportMouseClick(pressed: null, released: day);
            WpfTestHost.DoIdle();
            Assert.AreEqual(0, rig.Picks.Count, "a release without a press picks nothing");

            rig.Selector.ReportMouseClick(pressed: day, released: day);
            WpfTestHost.DoIdle();
            CollectionAssert.AreEqual(new[] { new DateOnly(2026, 11, 24) }, rig.Picks, "a press and a release on the same day picks it");
            Assert.IsFalse(rig.Popup.IsOpen, "the host closed the popup from PickCommand");
        });
    }

    // The mouse path and the Click event of the same gesture report the day once.
    [TestMethod, TestCategory("Wpf")]
    public void MouseClickThatAlsoRaisesClick_ReportsTheDayOnce()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector(new DateTime(2026, 11, 20));
            Open(rig);
            var calendar = WpfTestHost.Find<Calendar>(rig.Window, "DateSelector.Calendar");
            var day = (CalendarDayButton)DayButton(calendar, new DateTime(2026, 11, 24));

            rig.Selector.ReportMouseClick(pressed: day, released: day);
            WpfTestHost.RaiseClick(day);
            WpfTestHost.DoIdle();

            CollectionAssert.AreEqual(new[] { new DateOnly(2026, 11, 24) }, rig.Picks);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ClearButton_ShowsOnlyWhenAsked_AndRunsTheClearCommand()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector();
            Open(rig);
            Assert.IsFalse(WpfTestHost.Exists(rig.Window, "DateSelector.Clear"), "no Clear button when none is asked for");

            rig.Selector.IsClearVisible = true;
            WpfTestHost.DoEvents();
            Assert.IsTrue(WpfTestHost.Exists(rig.Window, "DateSelector.Clear"), "the Clear button shows when asked for");

            WpfTestHost.Click(WpfTestHost.Find<Button>(rig.Window, "DateSelector.Clear"));
            Assert.AreEqual(1, rig.ClearCount, "the click ran ClearCommand once");
            Assert.AreEqual(0, rig.Picks.Count, "Clear reports no date");
        });
    }

    // D-02: whatever the arrows or the month buttons did, a reopened selector shows what it is given: the selection when there is one,
    // else the month of DisplayDate with no selection.
    [TestMethod, TestCategory("Wpf")]
    public void Reopening_ShowsTheGivenSelectionAgain()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector(new DateTime(2026, 11, 20));
            Open(rig);
            var calendar = WpfTestHost.Find<Calendar>(rig.Window, "DateSelector.Calendar");
            WpfTestHost.PressKey(Focused(), Key.Right);
            WpfTestHost.PressKey(Focused(), Key.PageDown);
            Assert.AreEqual(12, calendar.DisplayDate.Month, "the USER moved the calendar away from the selection");
            WpfTestHost.PressKey(Focused(), Key.Escape);
            Assert.IsFalse(rig.Popup.IsOpen);

            Open(rig);

            Assert.AreEqual(new DateTime(2026, 11, 20), calendar.SelectedDate, "the given selection is shown again");
            Assert.AreEqual(2026, calendar.DisplayDate.Year);
            Assert.AreEqual(11, calendar.DisplayDate.Month);
        });

        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector();
            Open(rig);
            var calendar = WpfTestHost.Find<Calendar>(rig.Window, "DateSelector.Calendar");
            WpfTestHost.PressKey(Focused(), Key.Right);
            WpfTestHost.PressKey(Focused(), Key.PageDown);
            Assert.AreEqual(12, calendar.DisplayDate.Month, "the USER moved the calendar away from the given month");
            WpfTestHost.PressKey(Focused(), Key.Escape);
            Assert.IsFalse(rig.Popup.IsOpen);

            Open(rig);

            Assert.IsNull(calendar.SelectedDate, "no selection when none is given");
            Assert.AreEqual(2026, calendar.DisplayDate.Year);
            Assert.AreEqual(11, calendar.DisplayDate.Month, "the month of DisplayDate");
        });
    }

    // D-06: one date formatter for every date shown; the XAML language is en-us, so dates are never formatted by a binding.
    [TestMethod, TestCategory("Unit")]
    public void DateText_FormatsWithTheCurrentCulture()
    {
        var date = new DateOnly(2026, 11, 15);
        Assert.AreEqual(date.ToString("d", CultureInfo.CurrentCulture), DateText.Format(date));

        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("it-IT");
            Assert.AreEqual("15/11/2026", DateText.Format(date));
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            Assert.AreEqual("11/15/2026", DateText.Format(date));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    // ITEM-22 / D-11: every focusable part of the Calendar (days, month and year buttons, header, previous, next) shows exactly
    // one project focus indicator and never the framework's dotted rectangle. The three display modes cover all the parts.
    [TestMethod, TestCategory("Wpf")]
    public void EveryFocusableCalendarPart_HasOneProjectFocusIndicator()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector();
            rig.Popup.IsOpen = true;
            WpfTestHost.DoIdle();
            var calendar = WpfTestHost.Find<Calendar>(rig.Window, "DateSelector.Calendar");

            var problems = new List<string>();
            var audited = 0;
            foreach (var mode in AllModes)
            {
                calendar.DisplayMode = mode;
                calendar.UpdateLayout();
                WpfTestHost.DoEvents();

                var parts = new List<FrameworkElement>();
                CollectFocusable(calendar, parts);
                audited += parts.Count;
                foreach (var part in parts)
                {
                    if (HasTheDefaultFocusVisual(part))
                    {
                        problems.Add($"{mode}: {Describe(part)} keeps the framework focus visual");
                    }

                    var indicators = (part.FocusVisualStyle is not null ? 1 : 0) + (TemplateShowsFocus(part) ? 1 : 0);
                    if (indicators != 1)
                    {
                        problems.Add($"{mode}: {Describe(part)} has {indicators} focus indicators");
                    }
                }
            }

            Assert.IsTrue(audited > 40, $"the audit really covered the calendar parts, saw {audited}");
            Assert.AreEqual(0, problems.Count, "Calendar parts without exactly one project focus indicator:\n" + string.Join("\n", problems.Distinct()));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Calendar_UsesTheProjectStyles()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector();
            rig.Popup.IsOpen = true;
            WpfTestHost.DoIdle();
            var calendar = WpfTestHost.Find<Calendar>(rig.Window, "DateSelector.Calendar");

            foreach (var key in ProjectCalendarStyleKeys)
            {
                Assert.IsNotNull(Application.Current.TryFindResource(key), $"{key} is an application resource");
            }

            Assert.AreSame(Application.Current.TryFindResource("Style.Calendar"), calendar.Style);
            Assert.AreSame(Application.Current.TryFindResource("Style.CalendarItem"), calendar.CalendarItemStyle);
            Assert.AreSame(Application.Current.TryFindResource("Style.CalendarDayButton"), calendar.CalendarDayButtonStyle);
            Assert.AreSame(Application.Current.TryFindResource("Style.CalendarButton"), calendar.CalendarButtonStyle);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void PreviousAndNext_UseTheChevronIcons()
    {
        WpfTestHost.Run(() =>
        {
            using var rig = ShowAnchoredSelector();
            rig.Popup.IsOpen = true;
            WpfTestHost.DoIdle();
            var calendar = WpfTestHost.Find<Calendar>(rig.Window, "DateSelector.Calendar");

            var left = Application.Current.TryFindResource("Icon.ChevronLeft");
            var right = Application.Current.TryFindResource("Icon.ChevronRight");
            Assert.IsNotNull(left, "Icon.ChevronLeft is defined");
            Assert.IsNotNull(right, "Icon.ChevronRight is defined");

            Assert.AreSame(left, IconOf(calendar, "PART_PreviousButton"), "the previous button draws the left chevron");
            Assert.AreSame(right, IconOf(calendar, "PART_NextButton"), "the next button draws the right chevron");
        });
    }

    // The geometry drawn by the Path inside the named template part.
    private static Geometry? IconOf(DependencyObject root, string partName)
    {
        var part = FindByName(root, partName) ?? throw new InvalidOperationException($"No template part '{partName}'.");
        return FindPath(part)?.Data;
    }

    private static FrameworkElement? FindByName(DependencyObject node, string name)
    {
        if (node is FrameworkElement { Name: var current } element && current == name)
        {
            return element;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            if (FindByName(VisualTreeHelper.GetChild(node, i), name) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private static System.Windows.Shapes.Path? FindPath(DependencyObject node)
    {
        if (node is System.Windows.Shapes.Path path)
        {
            return path;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            if (FindPath(VisualTreeHelper.GetChild(node, i)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private static void CollectFocusable(DependencyObject node, List<FrameworkElement> parts)
    {
        if (node is FrameworkElement { IsVisible: true, Focusable: true } element)
        {
            parts.Add(element);
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            CollectFocusable(VisualTreeHelper.GetChild(node, i), parts);
        }
    }

    // Same two predicates as TabStopTests (copied, they are private there): a focus visual is the framework default when it is set
    // and is not one of the project's keyed "Style.FocusVisual.*" styles; a template shows focus through a trigger on keyboard focus.
    private static bool HasTheDefaultFocusVisual(FrameworkElement element) =>
        element.FocusVisualStyle is { } style && !ProjectFocusVisualStyles.Value.Contains(style);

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

    private static bool TemplateShowsFocus(FrameworkElement element) =>
        element is Control { Template: { } template }
        && template.Triggers.OfType<Trigger>().Any(trigger =>
            trigger.Property == UIElement.IsKeyboardFocusedProperty
            || trigger.Property == UIElement.IsFocusedProperty
            || trigger.Property == UIElement.IsKeyboardFocusWithinProperty);

    private static string Describe(FrameworkElement element)
    {
        var focusVisual = element.FocusVisualStyle is null ? "null" : HasTheDefaultFocusVisual(element) ? "DEFAULT" : "project";
        var name = element is FrameworkElement { Name: { Length: > 0 } } ? element.Name : "";
        return $"{element.GetType().Name}[name='{name}', focusVisual={focusVisual}]";
    }

    // A window with an anchor Button and a Popup holding a DateSelectorView in the raised panel, plus a window-level Esc binding
    // that counts how often it runs (the stand-in of EditItem.Close).
    private static Rig ShowAnchoredSelector(DateTime? selected = null, bool clearVisible = false)
    {
        var anchor = new Button { Content = "Anchor" };
        AutomationProperties.SetAutomationId(anchor, "Test.Anchor");

        var picks = new List<DateOnly>();
        var selector = new DateSelectorView { DisplayDate = DisplayMonth, SelectedDate = selected, IsClearVisible = clearVisible };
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
        selector.ClearCommand = new RelayCommand(() =>
        {
            rig.ClearCount++;
            popup.IsOpen = false;
        });
        window.InputBindings.Add(new KeyBinding(new RelayCommand(() => rig.EscapeCount++), ActionKeyBindings.ParseGesture("Esc")));
        return rig;
    }

    private static void Open(Rig rig)
    {
        rig.Popup.IsOpen = true;
        WpfTestHost.DoIdle();
    }

    // The element that has keyboard focus inside the open popup.
    private static IInputElement Focused() => Keyboard.FocusedElement;

    // The date of the day button that has keyboard focus, or null when focus is elsewhere.
    private static DateTime? FocusedDay() => Keyboard.FocusedElement is CalendarDayButton { DataContext: DateTime day } ? day.Date : null;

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

        public int ClearCount { get; set; }

        public void Dispose()
        {
            Popup.IsOpen = false;
            Window.Close();
        }
    }
}
