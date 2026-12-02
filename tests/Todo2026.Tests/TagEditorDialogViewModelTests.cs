using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Tags;

namespace Todo2026.Tests;

// The TAG dialog (Create new TAG, Edit TAG; D-OPEN-2, P4-09): name, color swatches and a #RRGGBB field. The dialog validates
// for display only; TagService validates again.
[TestClass]
public sealed class TagEditorDialogViewModelTests
{
    private const string Lavender = "#C9D6F5";
    private const string Indigo = "#2E3A6E";

    // Looks up nothing: no other TAG has the typed name.
    private static string? NoOther(string name) => null;

    private static TagEditorDialogViewModel Create(Func<string, string?>? findOther = null) =>
        new(TagEditorMode.Create, "", Lavender, TagColors.Palette, findOther ?? NoOther);

    private static TagEditorDialogViewModel Edit(string name, string color, Func<string, string?>? findOther = null) =>
        new(TagEditorMode.Edit, name, color, TagColors.Palette, findOther ?? NoOther);

    // The hex values of the checked swatches, in swatch order.
    private static void AssertChecked(TagEditorDialogViewModel dialog, params string[] expected) =>
        CollectionAssert.AreEqual(expected, dialog.Swatches.Where(swatch => swatch.IsChecked).Select(swatch => swatch.Hex).ToArray());

    [TestMethod, TestCategory("Unit")]
    public void Create_HasItsHeadingAndLabel_AndPreselectsTheGivenColor()
    {
        var dialog = Create();

        Assert.AreEqual("New TAG", dialog.Heading);
        Assert.AreEqual("Create", dialog.ConfirmLabel);
        Assert.AreEqual(Lavender, dialog.Hex);
        CollectionAssert.AreEqual(TagColors.Palette.ToArray(), dialog.Swatches.Select(swatch => swatch.Hex).ToArray());
        AssertChecked(dialog, Lavender);
    }

    [TestMethod, TestCategory("Unit")]
    public void Create_BlankName_DisablesConfirm_WithoutAMessage()
    {
        var dialog = Create();

        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("", dialog.Message);
        Assert.IsFalse(dialog.HasMessage);
    }

    [TestMethod, TestCategory("Unit")]
    public void Create_NameWithSpaces_DisablesConfirm_AndSaysSo()
    {
        var dialog = Create();

        dialog.Name = "a b";

        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("Spaces are not allowed.", dialog.Message);
        Assert.IsTrue(dialog.HasMessage);
    }

    [TestMethod, TestCategory("Unit")]
    public void Create_AValidName_EnablesConfirm_WithoutAMessage()
    {
        var dialog = Create();

        dialog.Name = "errands";

        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("", dialog.Message);
    }

    [TestMethod, TestCategory("Unit")]
    public void Create_ANameThatExists_StaysEnabled_AndAnnouncesTheRecolor()
    {
        var dialog = Create(name => string.Equals(name, "work", StringComparison.OrdinalIgnoreCase) ? "Work" : null);

        dialog.Name = "work";

        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("A TAG named 'Work' exists: its color will change.", dialog.Message);
    }

    [TestMethod, TestCategory("Unit")]
    public void AnInvalidHex_DisablesConfirm_AndNamesTheFormat()
    {
        var dialog = Create();
        dialog.Name = "errands";

        dialog.Hex = "#12";

        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("Enter a color as #RRGGBB.", dialog.Message);
        AssertChecked(dialog);
    }

    [TestMethod, TestCategory("Unit")]
    public void ChoosingASwatch_WritesItsHexIntoTheField_AndChecksOnlyIt()
    {
        var dialog = Create();

        dialog.SelectSwatchCommand.Execute(Indigo);

        Assert.AreEqual(Indigo, dialog.Hex);
        AssertChecked(dialog, Indigo);
    }

    [TestMethod, TestCategory("Unit")]
    public void TypingAPaletteHex_ChecksThatSwatch_IgnoringCase()
    {
        var dialog = Create();

        dialog.Hex = "#2e3a6e";

        AssertChecked(dialog, Indigo);
        Assert.AreEqual(TagColors.Palette.Count, dialog.Swatches.Count, "no custom swatch for a palette color");
    }

    [TestMethod, TestCategory("Unit")]
    public void TypingAnotherValidHex_AddsOneCustomSwatch_Checked_AndReplacesItNextTime()
    {
        var dialog = Create();

        dialog.Hex = "#112233";
        Assert.AreEqual(TagColors.Palette.Count + 1, dialog.Swatches.Count);
        AssertChecked(dialog, "#112233");

        dialog.Hex = "#445566";
        Assert.AreEqual(TagColors.Palette.Count + 1, dialog.Swatches.Count, "still one custom swatch");
        AssertChecked(dialog, "#445566");
    }

    [TestMethod, TestCategory("Unit")]
    public void Confirm_CompletesWithTheNameAndTheUpperCaseColor()
    {
        var host = new DialogHost();
        var dialog = Create();
        var shown = host.ShowAsync(dialog);
        dialog.Name = "errands";
        dialog.Hex = "#e3ebfb";

        dialog.ConfirmCommand.Execute(null);

        Assert.IsTrue(shown.IsCompletedSuccessfully);
        Assert.AreEqual(new TagEditorResult("errands", "#E3EBFB"), shown.Result);
    }

    [TestMethod, TestCategory("Unit")]
    public void Confirm_WhileDisabled_CompletesNothing()
    {
        var host = new DialogHost();
        var dialog = Create();
        var shown = host.ShowAsync(dialog);

        dialog.ConfirmCommand.Execute(null);

        Assert.IsFalse(shown.IsCompleted);
        Assert.IsTrue(host.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void Cancel_CompletesWithNull()
    {
        var host = new DialogHost();
        var dialog = Create();
        var shown = host.ShowAsync(dialog);
        dialog.Name = "errands";

        dialog.CancelCommand.Execute(null);

        Assert.IsTrue(shown.IsCompletedSuccessfully);
        Assert.IsNull(shown.Result);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_IsPrefilled_AndTheUnchangedTagCannotBeSaved()
    {
        var dialog = Edit("work", Indigo);

        Assert.AreEqual("Edit TAG", dialog.Heading);
        Assert.AreEqual("Save", dialog.ConfirmLabel);
        Assert.AreEqual("work", dialog.Name);
        Assert.AreEqual(Indigo, dialog.Hex);
        AssertChecked(dialog, Indigo);
        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null), "no change");
        Assert.AreEqual("", dialog.Message);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_ANonPaletteColor_IsShownAsAnExtraCheckedSwatch()
    {
        var dialog = Edit("work", "#123456");

        Assert.AreEqual(TagColors.Palette.Count + 1, dialog.Swatches.Count);
        AssertChecked(dialog, "#123456");
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_ANewColor_EnablesSave()
    {
        var dialog = Edit("work", Indigo);

        dialog.SelectSwatchCommand.Execute(Lavender);

        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_TheNameOfAnotherTag_DisablesSave_WithTheCollisionMessage()
    {
        var dialog = Edit("work", Indigo, name => string.Equals(name, "home", StringComparison.OrdinalIgnoreCase) ? "home" : null);

        dialog.Name = "home";

        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("A TAG with this name already exists.", dialog.Message);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_ACaseOnlyRename_IsAllowed()
    {
        // The lookup of the page excludes the edited TAG itself, so "WORK" finds no other TAG.
        var dialog = Edit("work", Indigo);

        dialog.Name = "WORK";

        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("", dialog.Message);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_ConfirmCompletesWithTheNewNameAndColor()
    {
        var host = new DialogHost();
        var dialog = Edit("work", Indigo);
        var shown = host.ShowAsync(dialog);
        dialog.Name = "job";

        dialog.ConfirmCommand.Execute(null);

        Assert.IsTrue(shown.IsCompletedSuccessfully);
        Assert.AreEqual(new TagEditorResult("job", Indigo), shown.Result);
    }

    // ---- Invisible characters (D-30, IN-02; RESEARCH Pitfall 11) ----

    private const string Invisible = "a\u200Bb";

    [TestMethod, TestCategory("Unit")]
    public void Create_ANameWithAnInvisibleCharacter_DisablesCreate_AndSaysSo()
    {
        var dialog = Create();

        dialog.Name = Invisible;

        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("Invisible characters are not allowed.", dialog.Message);
        Assert.IsTrue(dialog.HasMessage);
    }

    // The stored name of the edited TAG stays usable: only a new color can be saved under it.
    [TestMethod, TestCategory("Unit")]
    public void Edit_AStoredNameWithAnInvisibleCharacter_CanBeSavedWithANewColor()
    {
        var dialog = Edit(Invisible, Indigo);

        Assert.AreEqual("", dialog.Message);
        dialog.SelectSwatchCommand.Execute(Lavender);

        Assert.IsTrue(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("", dialog.Message);
    }

    [TestMethod, TestCategory("Unit")]
    public void Edit_RenamingToANameWithAnInvisibleCharacter_DisablesSave_AndSaysSo()
    {
        var dialog = Edit("work", Indigo);

        dialog.Name = "wo\u200Brk";

        Assert.IsFalse(dialog.ConfirmCommand.CanExecute(null));
        Assert.AreEqual("Invisible characters are not allowed.", dialog.Message);
    }
}
