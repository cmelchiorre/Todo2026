using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using Todo2026.App.Services;
using Todo2026.Core.Actions;
using Todo2026.Core.Contents;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// The lists of the Contents editor (ui-ux-specs 2.4, "Lists in Contents"): the toolbar buttons and shortcuts, switching only the
// lines at hand, Tab / Shift+Tab nesting, the marker of each level and the indentation.
[TestClass]
public sealed class ContentsListsTests
{
    private const ModifierKeys CtrlShift = ModifierKeys.Control | ModifierKeys.Shift;

    // ----- The document model, without a window -----

    private static RichTextBox EditorWith(params string[] lines)
    {
        var document = new FlowDocument();
        foreach (var line in lines)
        {
            document.Blocks.Add(new Paragraph(new Run(line)));
        }

        return new RichTextBox { Document = document };
    }

    private static Paragraph Line(RichTextBox editor, string text) =>
        editor.Document.Blocks.SelectMany(Flat).Single(p => TextOf(p) == text);

    // The text of a line without its marker (a list line reads "bullet, tab, text").
    private static string TextOf(Paragraph paragraph) => new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text.Split('	')[^1];

    private static IEnumerable<Paragraph> Flat(Block block) => block switch
    {
        Paragraph paragraph => [paragraph],
        List list => list.ListItems.SelectMany(item => item.Blocks.SelectMany(Flat)),
        _ => [],
    };

    private static void Select(RichTextBox editor, string from, string? to = null)
    {
        editor.Selection.Select(Line(editor, from).ContentStart, Line(editor, to ?? from).ContentEnd);
    }

    private static void Caret(RichTextBox editor, string line)
    {
        var start = Line(editor, line).ContentStart;
        editor.Selection.Select(start, start);
    }

    // One word per line: "-" a normal line, "B1" a bulleted line of level 1, "N2" a numbered line of level 2.
    private static string Shape(RichTextBox editor) => string.Join(
        " ",
        editor.Document.Blocks.SelectMany(Flat).Select(p => Describe(p) + ":" + TextOf(p)));

    private static string Describe(Paragraph paragraph)
    {
        var kind = ContentsLists.KindOf(paragraph);
        if (kind == ContentsListKind.None)
        {
            return "-";
        }

        var level = 0;
        for (DependencyObject? node = paragraph; node is not null; node = LogicalTreeHelper.GetParent(node))
        {
            level += node is List ? 1 : 0;
        }

        return (kind == ContentsListKind.Bulleted ? "B" : "N") + level;
    }

    private static List<List> ListsOf(RichTextBox editor)
    {
        var found = new List<List>();
        void Visit(BlockCollection blocks)
        {
            foreach (var block in blocks)
            {
                if (block is List list)
                {
                    found.Add(list);
                    foreach (var item in list.ListItems)
                    {
                        Visit(item.Blocks);
                    }
                }
            }
        }

        Visit(editor.Document.Blocks);
        return found;
    }

    [TestMethod, TestCategory("Wpf")]
    public void ToggleOnANormalLine_MakesItAListLine_AndAgainRemovesIt()
    {
        WpfTestHost.Run(() =>
        {
            var editor = EditorWith("one", "two", "three");
            Caret(editor, "two");

            Assert.IsTrue(ContentsLists.Toggle(editor, ContentsListKind.Bulleted));
            Assert.AreEqual("-:one B1:two -:three", Shape(editor));

            Assert.IsTrue(ContentsLists.Toggle(editor, ContentsListKind.Bulleted));
            Assert.AreEqual("-:one -:two -:three", Shape(editor));
            Assert.AreEqual(0, ListsOf(editor).Count);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void SwitchingKind_ChangesOnlyTheCurrentLine_NotTheWholeList()
    {
        WpfTestHost.Run(() =>
        {
            var editor = EditorWith("a", "b", "c", "d");
            Select(editor, "a", "d");
            ContentsLists.Toggle(editor, ContentsListKind.Numbered);
            Assert.AreEqual("N1:a N1:b N1:c N1:d", Shape(editor));

            Caret(editor, "b");
            ContentsLists.Toggle(editor, ContentsListKind.Bulleted);

            Assert.AreEqual("N1:a B1:b N1:c N1:d", Shape(editor));
            var lists = ListsOf(editor).ToList();
            Assert.AreEqual(3, lists.Count);
            Assert.AreEqual(1, lists[0].StartIndex);
            Assert.AreEqual(3, lists[2].StartIndex, "the numbering of the part below keeps counting (1, 2, then 3 stays 3)");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void SwitchingKind_OfSeveralSelectedLines_ChangesOnlyThose()
    {
        WpfTestHost.Run(() =>
        {
            var editor = EditorWith("a", "b", "c", "d");
            Select(editor, "a", "d");
            ContentsLists.Toggle(editor, ContentsListKind.Bulleted);

            Select(editor, "b", "c");
            ContentsLists.Toggle(editor, ContentsListKind.Numbered);

            Assert.AreEqual("B1:a N1:b N1:c B1:d", Shape(editor));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ASelectionThatEndsAtTheStartOfTheNextLine_DoesNotIncludeIt()
    {
        WpfTestHost.Run(() =>
        {
            var editor = EditorWith("a", "b");
            editor.Selection.Select(Line(editor, "a").ContentStart, Line(editor, "b").ContentStart);

            ContentsLists.Toggle(editor, ContentsListKind.Bulleted);

            Assert.AreEqual("B1:a -:b", Shape(editor));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Indent_NestsUnderTheLineAbove_AndEachLevelHasItsMarker()
    {
        WpfTestHost.Run(() =>
        {
            var editor = EditorWith("l1", "l2", "l3", "l4", "l5", "l6");
            Select(editor, "l1", "l6");
            ContentsLists.Toggle(editor, ContentsListKind.Bulleted);
            for (var level = 2; level <= 6; level++)
            {
                Caret(editor, "l" + level);
                for (var i = 1; i < level; i++)
                {
                    Assert.IsTrue(ContentsLists.Indent(editor));
                }
            }

            Assert.AreEqual("B1:l1 B2:l2 B3:l3 B4:l4 B5:l5 B6:l6", Shape(editor));
            CollectionAssert.AreEqual(
                new[]
                {
                    TextMarkerStyle.Disc, TextMarkerStyle.Square, TextMarkerStyle.Box, TextMarkerStyle.Circle,
                    TextMarkerStyle.Disc, TextMarkerStyle.Square,
                },
                ListsOf(editor).Select(l => l.MarkerStyle).ToArray(),
                "bullets: disc, hollow square, solid square, circle, then repeating");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void NumberedLevels_AreDecimal_LowerLatin_LowerRoman_ThenRepeat()
    {
        WpfTestHost.Run(() =>
        {
            var editor = EditorWith("l1", "l2", "l3", "l4");
            Select(editor, "l1", "l4");
            ContentsLists.Toggle(editor, ContentsListKind.Numbered);
            for (var level = 2; level <= 4; level++)
            {
                Caret(editor, "l" + level);
                for (var i = 1; i < level; i++)
                {
                    ContentsLists.Indent(editor);
                }
            }

            CollectionAssert.AreEqual(
                new[] { TextMarkerStyle.Decimal, TextMarkerStyle.LowerLatin, TextMarkerStyle.LowerRoman, TextMarkerStyle.Decimal },
                ListsOf(editor).Select(l => l.MarkerStyle).ToArray());
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Indent_OnTheFirstLineOfAList_AndBeyondTheMaximumLevel_ChangesNothing()
    {
        WpfTestHost.Run(() =>
        {
            var lines = Enumerable.Range(1, ContentsLists.MaxLevel + 1).Select(n => "l" + n).ToArray();
            var editor = EditorWith(lines);
            Select(editor, lines[0], lines[^1]);
            ContentsLists.Toggle(editor, ContentsListKind.Bulleted);

            Caret(editor, "l1");
            Assert.IsFalse(ContentsLists.Indent(editor), "no line above to nest under");

            for (var n = 2; n <= lines.Length; n++)
            {
                Caret(editor, "l" + n);
                for (var i = 1; i < n; i++)
                {
                    Assert.AreEqual(i < ContentsLists.MaxLevel, ContentsLists.Indent(editor), $"line {n}, nesting {i}");
                }
            }

            Assert.AreEqual($"B{ContentsLists.MaxLevel}", Describe(Line(editor, "l9")));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Outdent_MovesOneLevelUp_AndOnTheFirstLevelRemovesTheListStatus()
    {
        WpfTestHost.Run(() =>
        {
            var editor = EditorWith("a", "b", "c");
            Select(editor, "a", "c");
            ContentsLists.Toggle(editor, ContentsListKind.Numbered);
            Caret(editor, "b");
            ContentsLists.Indent(editor);
            Assert.AreEqual("N1:a N2:b N1:c", Shape(editor));

            ContentsLists.Outdent(editor);
            Assert.AreEqual("N1:a N1:b N1:c", Shape(editor));
            Assert.AreEqual(1, ListsOf(editor).Count, "the three lines are one list again");

            ContentsLists.Outdent(editor);
            Assert.AreEqual("N1:a -:b N1:c", Shape(editor));
            Assert.AreEqual(3, ListsOf(editor).Last().StartIndex, "the numbering below keeps counting");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Outdent_KeepsTheLinesBelowUnderTheirNewParent()
    {
        WpfTestHost.Run(() =>
        {
            var editor = EditorWith("a", "b", "c", "d");
            Select(editor, "a", "d");
            ContentsLists.Toggle(editor, ContentsListKind.Bulleted);
            Select(editor, "b", "d");
            ContentsLists.Indent(editor);
            Caret(editor, "c");
            ContentsLists.Indent(editor);
            Assert.AreEqual("B1:a B2:b B3:c B2:d", Shape(editor));

            Caret(editor, "b");
            ContentsLists.Outdent(editor);

            // c was a child of b and stays one: a level cannot skip the line above it.
            Assert.AreEqual("B1:a B1:b B2:c B2:d", Shape(editor));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheSelectionAndTheTextSurviveACommand()
    {
        WpfTestHost.Run(() =>
        {
            var editor = EditorWith("alpha", "beta");
            var line = Line(editor, "beta");
            var start = line.ContentStart.GetPositionAtOffset(2)!;
            var end = line.ContentStart.GetPositionAtOffset(4)!;
            editor.Selection.Select(start, end);

            ContentsLists.Toggle(editor, ContentsListKind.Numbered);

            Assert.AreEqual("et", editor.Selection.Text.Split('\t')[^1]);
            Assert.AreEqual("-:alpha N1:beta", Shape(editor));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ListsMadeByTheCommands_PassTheWhitelist_AndReload()
    {
        WpfTestHost.Run(() =>
        {
            var editor = EditorWith("a", "b", "c");
            Select(editor, "a", "c");
            ContentsLists.Toggle(editor, ContentsListKind.Numbered);
            Caret(editor, "b");
            ContentsLists.Indent(editor);
            Caret(editor, "c");
            ContentsLists.Toggle(editor, ContentsListKind.Bulleted);

            var stored = ContentsCodec.Serialize(editor.Document);

            Assert.IsTrue(ContentsXaml.TryValidate(stored, out var reason), reason);
            Assert.IsTrue(ContentsCodec.TryLoad(stored, out var document));
            Assert.AreEqual(stored, ContentsCodec.Serialize(document));
        });
    }

    // ----- The editor view -----

    private static ContentsToolbarTests.ToolbarHost OpenWith(BacklogFixture fixture, params string[] lines)
    {
        var id = ContentsToolbarTests.SeedWithText(fixture, lines[0]);
        var host = ContentsToolbarTests.ToolbarHost.Open(fixture, id);
        var document = new FlowDocument();
        foreach (var line in lines)
        {
            document.Blocks.Add(new Paragraph(new Run(line)));
        }

        host.Editor.Document = document;
        host.FocusEditor();
        return host;
    }

    // True when the editor itself handled the key (the events are looked at on the editor, before its ancestors see them).
    private static bool EditorHandles(RichTextBox editor, Key key, ModifierKeys modifiers)
    {
        var handled = false;
        void Watch(object sender, KeyEventArgs e) => handled |= e.Handled;
        editor.AddHandler(Keyboard.PreviewKeyDownEvent, (KeyEventHandler)Watch, true);
        editor.AddHandler(Keyboard.KeyDownEvent, (KeyEventHandler)Watch, true);
        try
        {
            WpfTestHost.PressModifiedKey(editor, key, modifiers);
        }
        finally
        {
            editor.RemoveHandler(Keyboard.PreviewKeyDownEvent, (KeyEventHandler)Watch);
            editor.RemoveHandler(Keyboard.KeyDownEvent, (KeyEventHandler)Watch);
        }

        return handled;
    }

    private static void Toggle(ToggleButton button)
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(button);
        ((IToggleProvider)peer.GetPattern(PatternInterface.Toggle)).Toggle();
        WpfTestHost.DoEvents();
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheToolbarButtons_DoWhatTheShortcutsDo_AndShowTheKindOfTheCaretLine()
    {
        using var fixture = BacklogFixture.Create(ContentsToolbarTests.Today);
        WpfTestHost.Run(() =>
        {
            using var host = OpenWith(fixture, "a", "b");
            var bulleted = host.Toggle("BulletedList");
            var numbered = host.Toggle("NumberedList");
            Assert.IsFalse(bulleted.Focusable, "the list buttons never take the keyboard focus");
            Assert.IsFalse(numbered.Focusable);
            Caret(host.Editor, "a");

            Toggle(bulleted);
            Assert.AreEqual("B1:a -:b", Shape(host.Editor));
            Assert.IsTrue(bulleted.IsChecked);
            Assert.IsFalse(numbered.IsChecked);
            Assert.IsTrue(host.Editor.IsKeyboardFocused, "the focus stays in the editor");

            Toggle(numbered);
            Assert.AreEqual("N1:a -:b", Shape(host.Editor));
            Assert.IsFalse(bulleted.IsChecked);
            Assert.IsTrue(numbered.IsChecked);

            Toggle(numbered);
            Assert.AreEqual("-:a -:b", Shape(host.Editor));
            Assert.IsFalse(numbered.IsChecked);
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TheShortcuts_CtrlShiftL_AndCtrlShiftN_ToggleTheLists()
    {
        using var fixture = BacklogFixture.Create(ContentsToolbarTests.Today);
        WpfTestHost.Run(() =>
        {
            using var host = OpenWith(fixture, "a", "b");
            Caret(host.Editor, "a");

            Assert.IsTrue(WpfTestHost.PressModifiedKey(host.Editor, Key.L, CtrlShift));
            Assert.AreEqual("B1:a -:b", Shape(host.Editor));

            Assert.IsTrue(WpfTestHost.PressModifiedKey(host.Editor, Key.N, CtrlShift));
            Assert.AreEqual("N1:a -:b", Shape(host.Editor), "only that line switches");
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void Tab_NestsAListLine_ShiftTab_MovesItUp_AndOnANormalLineTheyAreLeftToTheFocus()
    {
        using var fixture = BacklogFixture.Create(ContentsToolbarTests.Today);
        WpfTestHost.Run(() =>
        {
            using var host = OpenWith(fixture, "a", "b", "plain");
            Select(host.Editor, "a", "b");
            ContentsLists.Toggle(host.Editor, ContentsListKind.Bulleted);

            Caret(host.Editor, "plain");
            Assert.IsFalse(EditorHandles(host.Editor, Key.Tab, ModifierKeys.None), "Tab on a normal line moves the focus");
            Assert.IsFalse(EditorHandles(host.Editor, Key.Tab, ModifierKeys.Shift), "so does Shift+Tab");

            Caret(host.Editor, "b");
            Assert.IsTrue(WpfTestHost.PressModifiedKey(host.Editor, Key.Tab, ModifierKeys.None));
            Assert.AreEqual("B1:a B2:b -:plain", Shape(host.Editor));

            Assert.IsTrue(WpfTestHost.PressModifiedKey(host.Editor, Key.Tab, ModifierKeys.None), "a line that cannot nest further still keeps Tab");
            Assert.IsTrue(WpfTestHost.PressModifiedKey(host.Editor, Key.Tab, ModifierKeys.Shift));
            Assert.AreEqual("B1:a B1:b -:plain", Shape(host.Editor));

            Caret(host.Editor, "a");
            Assert.IsTrue(WpfTestHost.PressModifiedKey(host.Editor, Key.Tab, ModifierKeys.Shift), "Shift+Tab on the first level removes the status");
            Assert.AreEqual("-:a B1:b -:plain", Shape(host.Editor));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void TabOnTheFirstLineOfAList_DoesNothing_AndStaysInTheEditor()
    {
        using var fixture = BacklogFixture.Create(ContentsToolbarTests.Today);
        WpfTestHost.Run(() =>
        {
            using var host = OpenWith(fixture, "a", "b");
            Select(host.Editor, "a", "b");
            ContentsLists.Toggle(host.Editor, ContentsListKind.Numbered);
            Caret(host.Editor, "a");

            Assert.IsTrue(WpfTestHost.PressModifiedKey(host.Editor, Key.Tab, ModifierKeys.None));

            Assert.AreEqual("N1:a N1:b", Shape(host.Editor));
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void ListMarkersStartAtTheLeftEdgeOfNormalText_AndEachLevelShiftsByTheSameStep()
    {
        using var fixture = BacklogFixture.Create(ContentsToolbarTests.Today);
        WpfTestHost.Run(() =>
        {
            using var host = OpenWith(fixture, "plain", "a", "b", "c");
            Select(host.Editor, "a", "c");
            ContentsLists.Toggle(host.Editor, ContentsListKind.Numbered);
            Caret(host.Editor, "b");
            ContentsLists.Indent(host.Editor);
            Caret(host.Editor, "c");
            ContentsLists.Indent(host.Editor);
            ContentsLists.Indent(host.Editor);
            host.Editor.UpdateLayout();

            double X(string text) => Line(host.Editor, text).ContentStart.GetCharacterRect(LogicalDirection.Forward).X;
            var left = X("plain");
            var step = X("a") - left;
            Assert.IsTrue(step is > 0 and <= 20, $"the text follows the marker closely, {step} DIPs from the left edge");
            Assert.AreEqual(step, X("b") - X("a"), 0.5, "level 2 is one step in");
            Assert.AreEqual(step, X("c") - X("b"), 0.5, "level 3 is one more step in");
            Assert.IsTrue(ListsOf(host.Editor).All(l => l.ReadLocalValue(Block.PaddingProperty) == DependencyProperty.UnsetValue),
                "the indentation is a style of the editor, not stored with the Contents");
        });
    }

    // ----- The registry rows -----

    [TestMethod, TestCategory("Unit")]
    public void TheListRows_AreRegistered_WithTheSpecShortcuts()
    {
        var rows = new (string Id, string[] Shortcuts)[]
        {
            ("EditItem.EditContent:BulletedList", ["Ctrl+Shift+L", "Ctrl+-"]),
            ("EditItem.EditContent:NumberedList", ["Ctrl+Shift+N"]),
            ("EditItem.EditContent:IndentListItem", ["Tab"]),
            ("EditItem.EditContent:OutdentListItem", ["Shift+Tab"]),
        };
        foreach (var (id, shortcuts) in rows)
        {
            var action = ActionRegistry.All.Single(a => a.Id == id);
            CollectionAssert.AreEqual(shortcuts, action.Shortcuts.ToArray(), id);
        }
    }
}
