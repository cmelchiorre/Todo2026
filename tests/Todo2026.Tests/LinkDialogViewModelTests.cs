using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Links;

namespace Todo2026.Tests;

// The link dialog (Edit ITEM Contents 3, 3a, 3b and Additional Information; P4-09, D-02, D-23): caption and target are both
// mandatory and the target must be a complete local path, a path inside the managed files folder, or an http, https or mailto
// address, otherwise the confirmation is disabled and a hint says why. The hint texts come from LinkRules (the single source).
[TestClass]
public sealed class LinkDialogViewModelTests
{
    private const string CaptionAndTarget = LinkRules.BothRequired;
    private const string TargetHint = LinkRules.TargetHint;

    private static LinkDialogViewModel NewLink(string caption = "", string target = "") =>
        new(new LinkContext(caption, target, false, null));

    // Shows the dialog in a host, runs Confirm (what Enter in a field runs) and reports whether it completed and with what.
    private static LinkResult? Capture(LinkDialogViewModel dialog, out bool completed)
    {
        var task = new DialogHost().ShowAsync(dialog);
        dialog.ConfirmCommand.Execute(null);
        completed = task.IsCompleted;
        return completed ? task.Result : null;
    }

    [TestMethod, TestCategory("Unit")]
    public void ANewLink_HasTheHeadingLink_AndAnExistingOneEditLink_BothPrefilled()
    {
        var created = new LinkDialogViewModel(new LinkContext("rent portal", "", false, null));
        Assert.AreEqual("Link", created.Heading);
        Assert.AreEqual("rent portal", created.Caption);
        Assert.AreEqual("", created.Target);
        Assert.AreEqual("Set link", created.ConfirmLabel);
        Assert.IsTrue(created.FocusTargetFirst, "a prefilled caption sends the first focus to the target");

        var edited = new LinkDialogViewModel(new LinkContext("rent portal", @"C:\My Docs\a b.docx", true, null));
        Assert.AreEqual("Edit link", edited.Heading);
        Assert.AreEqual("rent portal", edited.Caption);
        Assert.AreEqual(@"C:\My Docs\a b.docx", edited.Target);

        Assert.IsFalse(NewLink().FocusTargetFirst, "with no caption the USER starts at the caption");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("", "https://example.com")]
    [DataRow("   ", "https://example.com")]
    [DataRow("Portal", "")]
    [DataRow("Portal", "   ")]
    [DataRow("", "")]
    public void ACaptionOrATargetThatIsEmptyOrWhiteSpace_DisablesTheConfirmation_WithTheMandatoryHint(string caption, string target)
    {
        var dialog = NewLink(caption, target);

        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual(CaptionAndTarget, dialog.Message);
        Assert.IsTrue(dialog.HasMessage);

        Capture(dialog, out var completed);
        Assert.IsFalse(completed, "Enter in a field does nothing while the confirmation is disabled");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("http://")]
    [DataRow("https://")]
    [DataRow("javascript:alert(1)")]
    [DataRow("ms-msdt:x")]
    [DataRow("search-ms:x")]
    [DataRow(@"C:Windows\x")]
    [DataRow("www.example.com")]
    [DataRow(@"..\..\Windows\x")]
    public void ATargetThatIsNotAcceptable_DisablesTheConfirmation_WithTheD02Hint(string target)
    {
        var dialog = NewLink("Portal", target);

        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual(TargetHint, dialog.Message);
        Capture(dialog, out var completed);
        Assert.IsFalse(completed);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(@"C:\My Docs\a b.docx")]
    [DataRow(@"Files\2026\11\note-1.docx")]
    [DataRow(@"\\server\share\x y.txt")]
    [DataRow("https://example.com/a?b=1#c")]
    [DataRow("https://example.com")]
    [DataRow("mailto:a@b.c")]
    public void AValidCaptionAndTarget_EnablesTheConfirmation_WithNoMessage(string target)
    {
        var dialog = NewLink("Portal", target);

        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("", dialog.Message);
        Assert.IsFalse(dialog.HasMessage);
    }

    [TestMethod, TestCategory("Unit")]
    public void AnExistingLinkWithARefusedScheme_ShowsTheHint_AndCannotBeConfirmed()
    {
        var dialog = new LinkDialogViewModel(new LinkContext("run", "javascript:x", true, null));

        Assert.AreEqual(TargetHint, dialog.Message);
        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Capture(dialog, out var completed);
        Assert.IsFalse(completed, "a refused target never reaches the document");
    }

    [TestMethod, TestCategory("Unit")]
    public void AnExistingManagedLink_KeepsItsRelativeTarget_AndCanBeConfirmed()
    {
        var dialog = new LinkDialogViewModel(new LinkContext("note", @"Files\2026\11\note-1.docx", true, null));

        var result = Capture(dialog, out var completed);

        Assert.IsTrue(completed, "a managed LINK's own target survives Edit (D-23)");
        Assert.AreEqual(new LinkResult("note", @"Files\2026\11\note-1.docx"), result);
    }

    [TestMethod, TestCategory("Unit")]
    public void TypingMakesTheConfirmationAvailable_AndTheHintGoesAway()
    {
        var dialog = NewLink();
        var changes = 0;
        dialog.ConfirmCommand.CanExecuteChanged += (_, _) => changes++;

        dialog.Caption = "Portal";
        dialog.Target = "https://example.com";

        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("", dialog.Message);
        Assert.IsTrue(changes > 0, "the button follows the fields");
    }

    [TestMethod, TestCategory("Unit")]
    public void TheResultTrimsTheEnds_AndKeepsTheInnerTextVerbatim()
    {
        var dialog = NewLink("  rent  portal ", "  C:\\My  Docs\\a b.docx\t");

        var result = Capture(dialog, out var completed);

        Assert.IsTrue(completed);
        Assert.AreEqual(new LinkResult("rent  portal", @"C:\My  Docs\a b.docx"), result);
    }

    [TestMethod, TestCategory("Unit")]
    public void Cancel_CompletesWithNoResult()
    {
        var dialog = NewLink("Portal", "https://example.com");
        var task = new DialogHost().ShowAsync(dialog);

        dialog.CancelCommand.Execute(null);

        Assert.IsTrue(task.IsCompleted);
        Assert.IsNull(task.Result);
    }
}
