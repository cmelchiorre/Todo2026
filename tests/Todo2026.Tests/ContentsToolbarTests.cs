using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.Views;
using Todo2026.Core.Contents;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;
using Todo2026.Core.Tags;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The formatting toolbar of the Contents editor (ITEM-06, Edit ITEM Contents 3; D-OPEN-3, P4-07): bold, italic, underline, a
// text color and a background color from fixed C# palettes. The toolbar never takes the keyboard focus from the editor, and
// every format survives Save and reopen and passes the Core whitelist.
[TestClass]
public sealed class ContentsToolbarTests
{
    internal static readonly DateOnly Today = new(2026, 11, 20);

    // The text and surface colors the palettes are measured against (Tokens.xaml: Color.SurfaceRaised, Color.TextPrimary).
    private const string SurfaceRaised = "#FFFFFF";
    private const string TextPrimary = "#1F2A44";
    private const double MinimumContrast = 4.5;

    private static readonly string[] ToolbarControls = ["Bold", "Italic", "Underline", "TextColor", "Background", "BulletedList", "NumberedList", "Link"];

    // ----- The palettes (D-OPEN-3) -----

    [TestMethod, TestCategory("Unit")]
    public void TextColors_HaveADefaultAndNamedDeepTones_EachReadableOnTheRaisedSurface()
    {
        var colors = ContentsPalette.TextColors;

        Assert.AreEqual(1, colors.Count(c => c.IsDefault), "exactly one default entry");
        Assert.AreEqual("Default", colors.Single(c => c.IsDefault).Name);
        Assert.IsTrue(colors.Count(c => !c.IsDefault) is >= 5 and <= 8, "about six named tones");
        Assert.IsTrue(colors.Any(c => c.Name == "Plum"));
        foreach (var color in colors)
        {
            var ratio = TagContrast.Ratio(TagContrast.Luminance(color.Hex), TagContrast.Luminance(SurfaceRaised));
            Assert.IsTrue(ratio >= MinimumContrast, $"{color.Name} {color.Hex} has contrast {ratio:0.00} on {SurfaceRaised}");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void BackgroundColors_HaveANoneAndSoftPastels_EachReadableUnderThePrimaryText()
    {
        var colors = ContentsPalette.BackgroundColors;

        Assert.AreEqual(1, colors.Count(c => c.IsDefault), "exactly one default entry");
        Assert.AreEqual("None", colors.Single(c => c.IsDefault).Name);
        Assert.IsTrue(colors.Count(c => !c.IsDefault) is >= 5 and <= 8, "about six soft pastels");
        Assert.IsTrue(colors.Any(c => c.Name == "Mint"));
        foreach (var color in colors)
        {
            var ratio = TagContrast.Ratio(TagContrast.Luminance(color.Hex), TagContrast.Luminance(TextPrimary));
            Assert.IsTrue(ratio >= MinimumContrast, $"{color.Name} {color.Hex} has contrast {ratio:0.00} under {TextPrimary}");
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void BothPalettes_HaveUniqueNames_ValidHex_AndNoPureBlack()
    {
        foreach (var palette in new[] { ContentsPalette.TextColors, ContentsPalette.BackgroundColors })
        {
            Assert.IsTrue(palette.Count > 0, "the palette is not empty");
            CollectionAssert.AllItemsAreUnique(palette.Select(c => c.Name).ToList());
            foreach (var color in palette)
            {
                Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(color.Hex, "^#[0-9A-F]{6}$"), $"{color.Name}: {color.Hex} is upper-case #RRGGBB");
                Assert.AreNotEqual("#000000", color.Hex, $"{color.Name} is pure black (ui-ux-specs 1.2)");
            }
        }

        var all = ContentsPalette.TextColors.Concat(ContentsPalette.BackgroundColors).Select(c => c.Name).ToList();
        CollectionAssert.AllItemsAreUnique(all, "the names are unique across both palettes (they are automation ids)");
    }

    // ----- The toolbar on a laid-out editor -----

    internal sealed class ToolbarHost : IDisposable
    {
        private ToolbarHost(BacklogFixture fixture, Guid id)
        {
            Fixture = fixture;
            Page = fixture.NewItemPage(id);
            View = new ItemPageView { DataContext = Page };
            Window = WpfTestHost.Show(View);
            Editor = WpfTestHost.Find<RichTextBox>(View, "ItemPage.Contents");
            Editor.UpdateLayout();
        }

        public BacklogFixture Fixture { get; }

        public App.ViewModels.ItemPageViewModel Page { get; }

        public ItemPageView View { get; }

        public Window Window { get; }

        public RichTextBox Editor { get; }

        public static ToolbarHost Open(BacklogFixture fixture, Guid id) => new(fixture, id);

        public ToggleButton Toggle(string name) => WpfTestHost.Find<ToggleButton>(View, "ItemPage.Contents." + name);

        public Button Button(string name) => WpfTestHost.Find<Button>(View, "ItemPage.Contents." + name);

        public void FocusEditor()
        {
            Editor.Focus();
            WpfTestHost.DoEvents();
        }

        public void Select(string text)
        {
            var range = FindText(Editor.Document, text);
            Editor.Selection.Select(range.Start, range.End);
        }

        // Opens the popup of a color button, chooses the color by its automation id (the way UI Automation selects it).
        public void ChooseColor(string button, string colorName)
        {
            WpfTestHost.Click(Button(button));
            var swatch = WpfTestHost.Find<RadioButton>(View, "ItemPage.Contents.Color." + colorName);
            Assert.IsFalse(swatch.Focusable, "a swatch never takes the focus from the editor");
            var peer = UIElementAutomationPeer.CreatePeerForElement(swatch);
            ((ISelectionItemProvider)peer.GetPattern(PatternInterface.SelectionItem)).Select();
            WpfTestHost.DoIdle();
        }

        public void Dispose()
        {
            Window.Close();
            Page.Dispose();
        }
    }

    internal static TextRange FindText(FlowDocument document, string text)
    {
        for (var pointer = document.ContentStart; pointer is not null; pointer = pointer.GetNextContextPosition(LogicalDirection.Forward))
        {
            if (pointer.GetPointerContext(LogicalDirection.Forward) != TextPointerContext.Text)
            {
                continue;
            }

            var index = pointer.GetTextInRun(LogicalDirection.Forward).IndexOf(text, StringComparison.Ordinal);
            if (index >= 0)
            {
                return new TextRange(pointer.GetPositionAtOffset(index), pointer.GetPositionAtOffset(index + text.Length));
            }
        }

        throw new AssertFailedException($"The text '{text}' is not in one run of the document.");
    }

    internal static Guid SeedWithText(BacklogFixture fixture, string text)
    {
        var item = Item.Create("Pay rent", "", Today.AddDays(-1));
        item.Contents = ContentsCodec.Serialize(new FlowDocument(new Paragraph(new Run(text))));
        return fixture.Seed(item)[0].Id;
    }

    private static void Toggle(ToggleButton button)
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(button);
        ((IToggleProvider)peer.GetPattern(PatternInterface.Toggle)).Toggle();
        WpfTestHost.DoEvents();
    }

    private static bool IsUnderlined(TextRange range) =>
        range.GetPropertyValue(Inline.TextDecorationsProperty) is TextDecorationCollection { Count: > 0 } decorations
        && decorations.Any(d => d.Location == TextDecorationLocation.Underline);

    internal static Color ColorOf(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    internal static Color? BrushColor(object value) => value is SolidColorBrush brush ? brush.Color : null;

    // ui-ux-specs 1.11 (D-29): bold, italic, underline and link have shortcuts and never take the keyboard focus (P4-07); the two
    // color buttons are the only Tab stops of the toolbar, so the palettes can be reached from the keyboard.
    [TestMethod, TestCategory("Wpf")]
    public void TheToolbarHasEightRoundButtons_OnlyTheTwoColorButtonsAreTabStops()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            Assert.AreEqual(8, ToolbarControls.Length, "eight round buttons");
            foreach (var name in ToolbarControls)
            {
                var control = WpfTestHost.Find<ButtonBase>(host.View, "ItemPage.Contents." + name);
                var isColorButton = name is "TextColor" or "Background";
                Assert.AreEqual(isColorButton, control.Focusable, isColorButton
                    ? $"{name} is a Tab stop (D-29)"
                    : $"{name} never takes the keyboard focus (P4-07)");
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Bold_Italic_Underline_ApplyToTheSelection_ShowChecked_AndToggleOff_WithTheFocusStayingInTheEditor()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            host.FocusEditor();
            host.Select("rent");
            var word = FindText(host.Editor.Document, "rent");

            Toggle(host.Toggle("Bold"));
            Assert.AreEqual(FontWeights.Bold, word.GetPropertyValue(TextElement.FontWeightProperty), "the selection is bold");
            Assert.IsTrue(host.Toggle("Bold").IsChecked, "the button shows checked");
            Toggle(host.Toggle("Bold"));
            Assert.AreNotEqual(FontWeights.Bold, word.GetPropertyValue(TextElement.FontWeightProperty), "again: not bold");
            Assert.IsFalse(host.Toggle("Bold").IsChecked);

            Toggle(host.Toggle("Italic"));
            Assert.AreEqual(FontStyles.Italic, word.GetPropertyValue(TextElement.FontStyleProperty));
            Assert.IsTrue(host.Toggle("Italic").IsChecked);
            Toggle(host.Toggle("Italic"));
            Assert.AreNotEqual(FontStyles.Italic, word.GetPropertyValue(TextElement.FontStyleProperty));

            Toggle(host.Toggle("Underline"));
            Assert.IsTrue(IsUnderlined(word));
            Assert.IsTrue(host.Toggle("Underline").IsChecked);
            Toggle(host.Toggle("Underline"));
            Assert.IsFalse(IsUnderlined(word));

            Assert.IsTrue(host.Editor.IsKeyboardFocused, "the editor kept the keyboard focus");
        });
    }

    // Ctrl+B and friends are the editor's own shortcuts: the toolbar follows the selection however the format changed.
    [TestMethod, TestCategory("Wpf")]
    public void TheToggleStateFollowsTheSelection_AlsoWhenTheFormatChangedByTheShortcut()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            host.FocusEditor();
            host.Select("rent");

            EditingCommands.ToggleBold.Execute(null, host.Editor);
            WpfTestHost.DoEvents();
            Assert.IsTrue(host.Toggle("Bold").IsChecked, "Ctrl+B is shown on the button");

            host.Select("today");
            WpfTestHost.DoEvents();
            Assert.IsFalse(host.Toggle("Bold").IsChecked, "another word, another state");

            host.Select("rent");
            WpfTestHost.DoEvents();
            Assert.IsTrue(host.Toggle("Bold").IsChecked);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TextColor_PlumColorsTheSelection_AndDefaultGivesBackTheEditorsOwnColor()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            host.FocusEditor();
            host.Select("rent");
            var word = FindText(host.Editor.Document, "rent");
            var plum = ContentsPalette.TextColors.Single(c => c.Name == "Plum");

            host.ChooseColor("TextColor", "Plum");
            Assert.AreEqual(ColorOf(plum.Hex), BrushColor(word.GetPropertyValue(TextElement.ForegroundProperty)), "the selection has the Plum foreground");
            Assert.IsFalse(WpfTestHost.Exists(host.View, "ItemPage.Contents.Color.Plum"), "choosing a color closed the popup");
            Assert.IsTrue(host.Editor.IsKeyboardFocused, "the editor kept the keyboard focus");

            host.ChooseColor("TextColor", "Default");
            Assert.AreEqual(BrushColor(host.Editor.Foreground), BrushColor(word.GetPropertyValue(TextElement.ForegroundProperty)), "Default is the editor's own text color");
            Assert.IsFalse(ContentsCodec.Serialize(host.Editor.Document).Contains("Foreground", StringComparison.Ordinal), "Default stores no color at all");
        });
    }

    // UAT 04 (check 8): the "no color" choice is a visible, named pill, not one more plain swatch.
    [TestMethod, TestCategory("Wpf")]
    public void TextColorPopup_ShowsTheDefaultChoiceWithItsName()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            host.FocusEditor();

            WpfTestHost.Click(host.Button("TextColor"));

            Assert.AreEqual("Default", WpfTestHost.Find<RadioButton>(host.View, "ItemPage.Contents.Color.Default").Content);
            Assert.AreEqual(ContentsPalette.TextColors.Count - 1, SwatchCount(host.View, "ItemPage.Contents.TextColors"), "the other colors stay round swatches");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void BackgroundPopup_ShowsTheNoneChoiceWithItsName()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            host.FocusEditor();

            WpfTestHost.Click(host.Button("Background"));

            Assert.AreEqual("None", WpfTestHost.Find<RadioButton>(host.View, "ItemPage.Contents.Color.None").Content);
            Assert.AreEqual(ContentsPalette.BackgroundColors.Count - 1, SwatchCount(host.View, "ItemPage.Contents.BackgroundColors"), "the other colors stay round swatches");
        });
    }

    private static int SwatchCount(DependencyObject view, string listId) =>
        WpfTestHost.Find<ItemsControl>(view, listId).Items.Count;

    [TestMethod, TestCategory("Wpf")]
    public void Background_MintHighlightsTheSelection_AndNoneTakesItAway()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            host.FocusEditor();
            host.Select("rent");
            var word = FindText(host.Editor.Document, "rent");
            var mint = ContentsPalette.BackgroundColors.Single(c => c.Name == "Mint");

            host.ChooseColor("Background", "Mint");
            Assert.AreEqual(ColorOf(mint.Hex), BrushColor(word.GetPropertyValue(TextElement.BackgroundProperty)), "the selection has the Mint background");

            host.ChooseColor("Background", "None");
            Assert.IsFalse(BrushColor(word.GetPropertyValue(TextElement.BackgroundProperty)) is { A: > 0 }, "None leaves no visible background");
            Assert.IsFalse(ContentsCodec.Serialize(host.Editor.Document).Contains("Background", StringComparison.Ordinal), "None stores no background at all");
        });
    }

    // A formatting step belongs to the current "Edit contents" visit: it is typed-like, not a step of its own.
    [TestMethod, TestCategory("Wpf")]
    public void Formatting_MarksTheContentsDirty_AndIsPartOfTheContentsVisit()
    {
        using var fixture = BacklogFixture.Create(Today);
        var id = SeedWithText(fixture, "Pay rent today");

        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            host.FocusEditor();
            host.Select("rent");

            Toggle(host.Toggle("Bold"));
            host.ChooseColor("TextColor", "Plum");

            Assert.IsTrue(host.Page.ContentsDirty);
            Assert.IsTrue(host.Page.HasChanges);
            Assert.AreEqual(0, host.Page.PageUndoCount, "nothing is a step until the visit ends");
            Assert.AreEqual("Undo: Edit contents", host.Page.History.UndoToolTip, "the open visit is offered as one pending step");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void AllTheFormats_SurviveSaveAndReopen_AndThePassTheWhitelist()
    {
        using var folder = new TempFolder();
        Guid id;
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false))
        {
            var fixture = BacklogFixture.Over(store.Database!, Today);
            id = SeedWithText(fixture, "bold italic under color marked end");

            WpfTestHost.Run(() =>
            {
                using var host = ToolbarHost.Open(fixture, id);
                host.FocusEditor();
                host.Select("bold");
                Toggle(host.Toggle("Bold"));
                host.Select("italic");
                Toggle(host.Toggle("Italic"));
                host.Select("under");
                Toggle(host.Toggle("Underline"));
                host.Select("color");
                host.ChooseColor("TextColor", "Plum");
                host.Select("marked");
                host.ChooseColor("Background", "Mint");

                Assert.IsTrue(host.Page.TrySave());
            });

            var stored = fixture.Items.FindById(id)!.Contents;
            Assert.IsTrue(ContentsXaml.TryValidate(stored, out var reason), "the stored document passes the whitelist: " + reason);
            StringAssert.Contains(ContentsXaml.ToPlainText(stored), "bold italic under color marked end");
            AssertFormats(fixture, id);
        }

        using var reopened = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        AssertFormats(BacklogFixture.Over(reopened.Database!, Today), id);
    }

    private static void AssertFormats(BacklogFixture fixture, Guid id) =>
        WpfTestHost.Run(() =>
        {
            using var host = ToolbarHost.Open(fixture, id);
            var document = host.Editor.Document;
            Assert.IsFalse(host.Page.HasChanges, "loading the formats is not an edit");
            Assert.AreEqual(FontWeights.Bold, FindText(document, "bold").GetPropertyValue(TextElement.FontWeightProperty));
            Assert.AreEqual(FontStyles.Italic, FindText(document, "italic").GetPropertyValue(TextElement.FontStyleProperty));
            Assert.IsTrue(IsUnderlined(FindText(document, "under")));
            Assert.AreEqual(
                ColorOf(ContentsPalette.TextColors.Single(c => c.Name == "Plum").Hex),
                BrushColor(FindText(document, "color").GetPropertyValue(TextElement.ForegroundProperty)));
            Assert.AreEqual(
                ColorOf(ContentsPalette.BackgroundColors.Single(c => c.Name == "Mint").Hex),
                BrushColor(FindText(document, "marked").GetPropertyValue(TextElement.BackgroundProperty)));
        });
}
