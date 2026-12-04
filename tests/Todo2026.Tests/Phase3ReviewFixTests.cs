using System.Windows;
using System.Windows.Controls;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.App.Views;
using Todo2026.App.Views.Dialogs;
using Todo2026.Core.Backlog;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Regression tests of the Phase 3 code review (03-REVIEW.md).
[TestClass]
public sealed class Phase3ReviewFixTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);
    private static readonly string[] Boxes = ["TitleBox", "DescriptionBox"];

    // CR-01: every box that takes a single line flattens pasted text before WPF cuts it at the first line break. The pasting
    // event is raised directly, so the USER's clipboard is not touched.
    [TestMethod, TestCategory("Wpf")]
    public void PastedLineBreaks_BecomeSpaces_InTheCaptureDialogBoxes()
    {
        WpfTestHost.Run(() =>
        {
            var view = new CaptureItemDialogView();
            foreach (var name in Boxes)
            {
                var box = (TextBox)view.FindName(name);
                Assert.IsTrue(SingleLinePaste.GetIsEnabled(box), name);
                Assert.AreEqual("one two three", Paste(box, "one\r\ntwo\u2028three"), name);
            }
        });
    }

    [TestMethod, TestCategory("Wpf")]
    public void PastedLineBreaks_BecomeSpaces_OnTheItemPage()
    {
        WpfTestHost.Run(() =>
        {
            var view = new ItemPageView();
            foreach (var name in Boxes)
            {
                var box = (TextBox)view.FindName(name);
                Assert.IsTrue(SingleLinePaste.GetIsEnabled(box), name);
                Assert.AreEqual("one two", Paste(box, "one\ntwo"), name);
            }
        });
    }

    // WR-01: after Discard the page holds the saved ITEM, whether or not leaving it then succeeds.
    [TestMethod, TestCategory("Unit")]
    public void Discard_ResetsTheDraftAndThePageHistory()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "Pay the rent";

        page.CloseCommand.Execute(null);
        fixture.AnswerUnsavedChanges(UnsavedChangesChoice.Discard);

        Assert.AreEqual("Pay rent", page.Title);
        Assert.IsFalse(page.HasChanges);
        Assert.IsFalse(page.SaveCommand.CanExecute(null));
        Assert.AreEqual(0, page.PageUndoCount);
    }

    // WR-02: a draft the Core refuses is explained by its own message, not as a bad folder path.
    [TestMethod, TestCategory("Unit")]
    public void ARefusedDraft_NamesItsReason_NotABadPath()
    {
        using var fixture = BacklogFixture.Create(Today);
        var item = fixture.Seed("Pay rent")[0];
        using var page = fixture.NewItemPage(item.Id);
        page.Title = "  ";

        Assert.IsFalse(page.TrySave());

        Assert.AreEqual(
            "The Title must contain at least one visible character. Your data is unchanged.",
            fixture.Notifications.Items.Single().Detail);
    }

    // CR-01: the characters beyond CR and LF that end a line in WPF.
    [TestMethod, TestCategory("Unit")]
    public void SingleLine_CoversEveryLineBreakCharacter() =>
        Assert.AreEqual("a b c d e f", ItemDraft.SingleLine("a\vb\fc\u0085d\u2028e\u2029f"));

    private static string Paste(TextBox box, string text)
    {
        var args = new DataObjectPastingEventArgs(new DataObject(DataFormats.UnicodeText, text), false, DataFormats.UnicodeText);
        box.RaiseEvent(args);
        return (string)args.DataObject.GetData(DataFormats.UnicodeText);
    }
}
