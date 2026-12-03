using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.Views;
using Todo2026.Core.Actions;
using Todo2026.Tests.Support;
using static Todo2026.Tests.ContentsToolbarTests;

namespace Todo2026.Tests;

// The keyboard path of the two Contents color palettes (D-29 fold-in, UI-07, ui-ux-specs 1.11): the color buttons are Tab stops
// before the editor; Space or Enter opens the palette with the current color highlighted; while it is open the keyboard focus
// stays where it was and the arrows move a highlight, Enter or Space applies it, Esc closes it without a change (and does not
// close the ITEM PAGE) and Tab closes it and moves on. The mouse path and the one-visit rule of the Contents are unchanged.
[TestClass]
public sealed class ContentsColorKeyboardTests
{
    private static readonly ContentsColor Plum = ContentsPalette.TextColors.Single(c => c.Name == "Plum");

    // The names of the palette choices that carry the keyboard highlight ring right now (only an open palette has any).
    private static List<string> Highlighted(ToolbarHost host) =>
        [.. ContentsPalette.TextColors.Concat(ContentsPalette.BackgroundColors)
            .Where(color => WpfTestHost.Exists(host.View, color.AutomationId)
                && ContentsEditorView.GetIsHighlighted(WpfTestHost.Find<RadioButton>(host.View, color.AutomationId)))
            .Select(color => color.Name)];

    private static Color AccentColor => ((SolidColorBrush)Application.Current.FindResource("Brush.Accent")).Color;

    // Exactly this one choice has the highlight.
    private static void AssertHighlighted(ToolbarHost host, string expected, string message = "") =>
        Assert.AreEqual(expected, string.Join(",", Highlighted(host)), message);

    private static bool IsOpen(ToolbarHost host, string colorName) =>
        WpfTestHost.Exists(host.View, "ItemPage.Contents.Color." + colorName);

    // Shift+Tab: the same traversal the key runs.
    private static void ShiftTab(ToolbarHost host)
    {
        ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Previous));
        WpfTestHost.DoEvents();
    }

    // Selects "rent", walks back to the Text color button with Shift+Tab, twice (Background color, then Text color).
    private static Button FocusTextColorButton(ToolbarHost host)
    {
        Foreground.Ensure(host.Window);
        host.FocusEditor();
        host.Select("rent");
        Assert.IsTrue(host.Editor.IsKeyboardFocused, "the editor has the keyboard focus");

        ShiftTab(host);
        Assert.AreSame(host.Button("Background"), Keyboard.FocusedElement, "Shift+Tab from the editor reaches the Background color button");
        ShiftTab(host);
        Assert.AreSame(host.Button("TextColor"), Keyboard.FocusedElement, "once more reaches the Text color button");
        return host.Button("TextColor");
    }

    private static void Press(Key key) => WpfTestHost.PressKey(Keyboard.FocusedElement, key);

    // The tracer: a text color chosen with the keyboard alone, and the editor is typed in again.
    [TestMethod, TestCategory("Wpf")]
    public void TextColor_CanBeChosenWithTheKeyboardOnly_AndTheEditorGetsTheFocusBackWithItsSelection()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            var button = FocusTextColorButton(host);

            Press(Key.Space);
            Assert.IsTrue(IsOpen(host, "Plum"), "Space on the Text color button opens its palette");
            AssertHighlighted(host, "Default", "nothing colored: the highlight is on Default");
            Assert.AreSame(button, Keyboard.FocusedElement, "the keyboard focus stays on the color button");

            Press(Key.Right);
            Press(Key.Right);
            AssertHighlighted(host, "Plum", "Right twice: the second swatch");
            Assert.AreSame(button, Keyboard.FocusedElement);
            Assert.IsFalse(host.Page.ContentsDirty, "moving the highlight changes nothing");

            Press(Key.Enter);
            var word = FindText(host.Editor.Document, "rent");
            Assert.AreEqual(ColorOf(Plum.Hex), BrushColor(word.GetPropertyValue(TextElement.ForegroundProperty)), "the selection has the Plum foreground");
            Assert.IsFalse(IsOpen(host, "Plum"), "the palette is closed");
            Assert.AreSame(host.Editor, Keyboard.FocusedElement, "the keyboard focus is back in the editor");
            Assert.AreEqual("rent", host.Editor.Selection.Text, "with its selection kept");

            Assert.IsTrue(host.Page.ContentsDirty);
            Assert.AreEqual("Undo: Edit contents", host.Page.History.UndoToolTip, "one pending Contents step");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void OpeningThePalette_HighlightsTheCurrentColorOfTheSelection()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            Foreground.Ensure(host.Window);
            host.FocusEditor();
            host.Select("rent");
            host.ChooseColor("TextColor", "Plum");

            ShiftTab(host);
            ShiftTab(host);
            Press(Key.Enter);

            AssertHighlighted(host, "Plum", "the selection is Plum");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ASelectionWithSeveralColors_OpensOnDefault()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            Foreground.Ensure(host.Window);
            host.FocusEditor();
            host.Select("rent");
            host.ChooseColor("TextColor", "Plum");
            host.Editor.SelectAll();

            ShiftTab(host);
            ShiftTab(host);
            Press(Key.Space);

            AssertHighlighted(host, "Default", "a mixed selection has no single color");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Arrows_MoveTheHighlightOverEveryChoice_AndWrapAround()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            FocusTextColorButton(host);
            Press(Key.Space);

            var names = ContentsPalette.TextColors.Select(color => color.Name).ToList();
            for (var i = 1; i < names.Count; i++)
            {
                Press(Key.Right);
                AssertHighlighted(host, names[i]);
            }

            Press(Key.Down);
            AssertHighlighted(host, names[0], "Down past the last swatch wraps to Default");
            Press(Key.Up);
            AssertHighlighted(host, names[^1], "Up from Default wraps to the last swatch");
            Press(Key.Left);
            AssertHighlighted(host, names[^2]);
            Assert.AreEqual("rent", host.Editor.Selection.Text, "the arrows never reach the editor");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Space_ChoosesTheHighlightedColor_LikeEnter()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            FocusTextColorButton(host);
            Press(Key.Enter);
            Assert.IsTrue(IsOpen(host, "Plum"), "Enter on the button opens the palette too");

            Press(Key.Right);
            Press(Key.Space);

            var word = FindText(host.Editor.Document, "rent");
            Assert.AreEqual(ColorOf(ContentsPalette.TextColors[1].Hex), BrushColor(word.GetPropertyValue(TextElement.ForegroundProperty)));
            Assert.IsFalse(IsOpen(host, "Plum"));
            Assert.AreSame(host.Editor, Keyboard.FocusedElement);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Highlight_DrawsTheKeyboardRing_OnTheSwatchAndOnTheLabelledChoice()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            FocusTextColorButton(host);
            Press(Key.Space);

            // The labelled choice: the border (reserved Border.Focus thickness) turns accent.
            var label = WpfTestHost.Find<RadioButton>(host.View, "ItemPage.Contents.Color.Default");
            label.ApplyTemplate();
            var root = (Border)label.Template.FindName("Root", label);
            Assert.AreEqual(AccentColor, ((SolidColorBrush)root.BorderBrush).Color, "the highlighted label has the accent border");
            Assert.AreEqual((Thickness)Application.Current.FindResource("Border.Focus"), root.BorderThickness, "no layout change");

            Press(Key.Right);
            var swatch = WpfTestHost.Find<RadioButton>(host.View, "ItemPage.Contents.Color.Indigo");
            swatch.ApplyTemplate();
            var ring = (UIElement)swatch.Template.FindName("FocusRing", swatch);
            Assert.AreEqual(Visibility.Visible, ring.Visibility, "the highlighted swatch shows the ring");
            Assert.IsFalse(swatch.Focusable, "a swatch never takes the keyboard focus");
            Assert.AreNotEqual(AccentColor, ((SolidColorBrush)((Border)label.Template.FindName("Root", label)).BorderBrush).Color, "the label is not highlighted anymore");
        });
    }

    // Background palette: the same handler; "None" first and wrapping.
    [TestMethod, TestCategory("Wpf")]
    public void BackgroundPalette_OpensOnNone_WrapsLeftToTheLastSwatch_AndEnterApplies()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            Foreground.Ensure(host.Window);
            host.FocusEditor();
            host.Select("rent");
            ShiftTab(host);
            Assert.AreSame(host.Button("Background"), Keyboard.FocusedElement);

            Press(Key.Space);
            Assert.IsTrue(IsOpen(host, "Mint"), "the Background palette is open");
            AssertHighlighted(host, "None", "no background: the highlight is on None");

            Press(Key.Left);
            var last = ContentsPalette.BackgroundColors[^1];
            AssertHighlighted(host, last.Name, "Left from None wraps to the last swatch");

            Press(Key.Enter);
            var word = FindText(host.Editor.Document, "rent");
            Assert.AreEqual(ColorOf(last.Hex), BrushColor(word.GetPropertyValue(TextElement.BackgroundProperty)));
            Assert.IsFalse(IsOpen(host, "Mint"));
            Assert.AreSame(host.Editor, Keyboard.FocusedElement);
            Assert.AreEqual("rent", host.Editor.Selection.Text);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void BackgroundPalette_OpensOnTheCurrentPastel()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            Foreground.Ensure(host.Window);
            host.FocusEditor();
            host.Select("rent");
            host.ChooseColor("Background", "Mint");

            ShiftTab(host);
            Press(Key.Space);

            AssertHighlighted(host, "Mint");
        });
    }

    // Esc: the palette closes, nothing changes, the focus stays on the color button.
    [TestMethod, TestCategory("Wpf")]
    public void Esc_ClosesThePaletteWithoutAChange_AndKeepsTheFocusOnTheButton()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            var button = FocusTextColorButton(host);
            Press(Key.Space);
            Press(Key.Right);

            Press(Key.Escape);

            Assert.IsFalse(IsOpen(host, "Plum"), "the palette is closed");
            Assert.AreSame(button, Keyboard.FocusedElement, "the focus stays on the color button");
            Assert.IsFalse(host.Page.ContentsDirty, "the Contents of the draft are unchanged");
            Assert.AreEqual(0, Highlighted(host).Count);
            var word = FindText(host.Editor.Document, "rent");
            Assert.AreNotEqual(ColorOf(ContentsPalette.TextColors[1].Hex), BrushColor(word.GetPropertyValue(TextElement.ForegroundProperty)));
        });
    }

    // The first Esc closes only the palette; a second one, on the button, closes the ITEM PAGE as usual (EditItem.Close).
    [TestMethod, TestCategory("Wpf")]
    public void Esc_OnAnOpenPalette_DoesNotCloseTheItemPage_ASecondEscDoes()
    {
        MainWindowHost.Run(window =>
        {
            var dashboard = (DashboardViewModel)window.DataContext;
            dashboard.CommandsByActionId[ActionRegistry.BacklogCreateItem.Id].Execute(null);
            WpfTestHost.DoEvents();
            var box = WpfTestHost.Find<TextBox>(window, "Capture.Title");
            box.Text = "Palette";
            WpfTestHost.PressKey(box, Key.Enter);
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), "the ITEM PAGE is open");
            WpfTestHost.DoIdle();

            Foreground.Ensure(window);
            var button = WpfTestHost.Find<Button>(window, "ItemPage.Contents.TextColor");
            button.Focus();
            WpfTestHost.DoEvents();
            Assert.AreSame(button, Keyboard.FocusedElement);

            WpfTestHost.PressKey(button, Key.Space);
            Assert.IsTrue(WpfTestHost.Exists(window, "ItemPage.Contents.Color.Plum"), "the palette is open");

            WpfTestHost.PressKey(button, Key.Escape);
            Assert.IsFalse(WpfTestHost.Exists(window, "ItemPage.Contents.Color.Plum"), "the first Esc closed the palette");
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Item"), "and the ITEM PAGE is still open");
            Assert.AreSame(button, Keyboard.FocusedElement);

            WpfTestHost.PressKey(button, Key.Escape);
            Assert.IsTrue(WpfTestHost.Exists(window, "Page.Backlog"), "the second Esc closes the ITEM PAGE as usual");
        });
    }

    // Tab closes the palette without a change and moves the focus to the next Tab stop (here the editor).
    [TestMethod, TestCategory("Wpf")]
    public void Tab_ClosesThePaletteWithoutAChange_AndMovesTheFocusOn()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            FocusTextColorButton(host);
            Press(Key.Space);
            Press(Key.Right);
            Assert.IsTrue(IsOpen(host, "Plum"));

            // The Tab key: the window sees it first (closes the palette, does not handle it), then the focus moves as usual.
            var tab = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(host.Window), 0, Key.Tab)
            {
                RoutedEvent = Keyboard.PreviewKeyDownEvent,
            };
            ((UIElement)Keyboard.FocusedElement).RaiseEvent(tab);
            Assert.IsFalse(tab.Handled, "Tab is not consumed by the palette");
            ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            WpfTestHost.DoEvents();

            Assert.IsFalse(IsOpen(host, "Plum"), "the palette is closed");
            Assert.AreSame(host.Button("Background"), Keyboard.FocusedElement, "the focus moved to the next Tab stop");
            Assert.IsFalse(host.Page.ContentsDirty, "no color was applied");
        });
    }

    // The mouse opens a palette while the editor keeps the keyboard focus; the keys then drive it and the editor never lost the
    // focus, so the change is part of the one open Contents visit.
    [TestMethod, TestCategory("Wpf")]
    public void APaletteOpenedWithTheMouse_IsDrivenByTheKeys_WithoutTheEditorEverLosingTheFocus()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            Foreground.Ensure(host.Window);
            host.FocusEditor();
            host.Select("rent");
            var lost = 0;
            host.Editor.LostKeyboardFocus += (_, _) => lost++;

            RaiseMouseClick(host.Button("TextColor"));
            Assert.IsTrue(IsOpen(host, "Plum"), "the click opened the palette");
            Assert.AreSame(host.Editor, Keyboard.FocusedElement, "the editor keeps the keyboard focus");
            AssertHighlighted(host, "Default");

            Press(Key.Right);
            Assert.AreEqual("rent", host.Editor.Selection.Text, "the arrow moved the highlight, not the caret");
            Press(Key.Enter);

            var word = FindText(host.Editor.Document, "rent");
            Assert.AreEqual(ColorOf(ContentsPalette.TextColors[1].Hex), BrushColor(word.GetPropertyValue(TextElement.ForegroundProperty)));
            Assert.IsFalse(IsOpen(host, "Plum"));
            Assert.AreSame(host.Editor, Keyboard.FocusedElement);
            Assert.AreEqual(0, lost, "the editor never lost the keyboard focus");
            Assert.AreEqual(0, host.Page.PageUndoCount, "nothing is a step until the visit ends");
            Assert.AreEqual("Undo: Edit contents", host.Page.History.UndoToolTip);
        });
    }

    // A mouse click on a color button does not take the focus (the button is a Tab stop); a second click closes the palette. The
    // palette must not open before the release: a real StaysOpen=false popup opened on the press closes again at once.
    [TestMethod, TestCategory("Wpf")]
    public void AMouseClickOnAColorButton_OpensAndClosesThePalette_AndLeavesTheFocusInTheEditor()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            Foreground.Ensure(host.Window);
            host.FocusEditor();
            host.Select("rent");

            RaiseMouse(host.Button("Background"), UIElement.PreviewMouseLeftButtonDownEvent);
            Assert.IsFalse(IsOpen(host, "Mint"), "nothing opens while the mouse button is held");
            RaiseMouse(host.Button("Background"), UIElement.PreviewMouseLeftButtonUpEvent);
            Assert.IsTrue(IsOpen(host, "Mint"));
            Assert.AreSame(host.Editor, Keyboard.FocusedElement, "the click did not move the keyboard focus to the button");

            RaiseMouseClick(host.Button("Background"));
            Assert.IsFalse(IsOpen(host, "Mint"), "a click on the open control closes it");
            Assert.AreSame(host.Editor, Keyboard.FocusedElement);
            Assert.AreEqual("rent", host.Editor.Selection.Text, "the selection is kept");
        });
    }

    private static void RaiseMouseClick(Button button)
    {
        RaiseMouse(button, UIElement.PreviewMouseLeftButtonDownEvent);
        RaiseMouse(button, UIElement.PreviewMouseLeftButtonUpEvent);
    }

    private static void RaiseMouse(Button button, RoutedEvent routedEvent)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
        {
            RoutedEvent = routedEvent,
            Source = button,
        };
        button.RaiseEvent(args);
        WpfTestHost.DoEvents();
    }
}
