using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.Tests;

// The unsaved-changes dialog of Close ITEM PAGE 2b-2b.4 (D-05, D-01).
[TestClass]
public sealed class UnsavedChangesDialogViewModelTests
{
    [TestMethod, TestCategory("Unit")]
    public void Texts_AreTheDecidedOnes()
    {
        var dialog = new UnsavedChangesDialogViewModel(true);

        Assert.AreEqual("Unsaved changes", dialog.Heading);
        Assert.AreEqual("Save your changes before closing?", dialog.Message);
        Assert.AreEqual("A title is required to save.", dialog.TitleRequiredMessage);
    }

    [TestMethod, TestCategory("Unit")]
    public void Cancel_IsTheResultOfEveryDismissal()
    {
        var host = new DialogHost();
        var dialog = new UnsavedChangesDialogViewModel(true);
        var result = host.ShowAsync(dialog);

        dialog.CancelCommand.Execute(null);

        Assert.AreEqual(UnsavedChangesChoice.Cancel, result.Result);
        Assert.AreEqual(UnsavedChangesChoice.Cancel, Activator.CreateInstance<UnsavedChangesChoice>(), "the zero value is Cancel");
        Assert.AreEqual(UnsavedChangesChoice.Cancel, Enum.GetValues<UnsavedChangesChoice>()[0], "Cancel is the first member");
        Assert.IsFalse(host.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void Save_AndDiscard_CompleteWithTheirChoice()
    {
        var host = new DialogHost();

        var saving = new UnsavedChangesDialogViewModel(true);
        var saved = host.ShowAsync(saving);
        saving.SaveCommand.Execute(null);
        Assert.AreEqual(UnsavedChangesChoice.Save, saved.Result);

        var discarding = new UnsavedChangesDialogViewModel(true);
        var discarded = host.ShowAsync(discarding);
        discarding.DiscardCommand.Execute(null);
        Assert.AreEqual(UnsavedChangesChoice.Discard, discarded.Result);
    }

    [TestMethod, TestCategory("Unit")]
    public void WithAValidTitle_SaveIsAvailable_AndTheSentenceIsHidden()
    {
        var dialog = new UnsavedChangesDialogViewModel(true);

        Assert.IsTrue(dialog.IsSaveAvailable);
        Assert.IsTrue(dialog.SaveCommand.CanExecute(null));
        Assert.IsFalse(dialog.IsTitleRequiredVisible);
    }

    [TestMethod, TestCategory("Unit")]
    public void WithABlankTitle_SaveIsDisabled_AndTheSentenceIsShown()
    {
        var host = new DialogHost();
        var dialog = new UnsavedChangesDialogViewModel(false);
        var result = host.ShowAsync(dialog);

        Assert.IsFalse(dialog.IsSaveAvailable);
        Assert.IsFalse(dialog.SaveCommand.CanExecute(null));
        Assert.IsTrue(dialog.IsTitleRequiredVisible);

        dialog.SaveCommand.Execute(null);
        Assert.IsFalse(result.IsCompleted, "even a direct Execute of a disabled Save completes nothing");
        Assert.IsTrue(dialog.DiscardCommand.CanExecute(null), "Discard stays available");
        Assert.IsTrue(dialog.CancelCommand.CanExecute(null), "Cancel stays available");

        dialog.DiscardCommand.Execute(null);
        Assert.AreEqual(UnsavedChangesChoice.Discard, result.Result);
    }
}
