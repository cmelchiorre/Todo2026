using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.Tests;

[TestClass]
public sealed class ArchiveDeleteDialogViewModelTests
{
    [TestMethod, TestCategory("Unit")]
    public void Archive_CompletesWithArchive()
    {
        var host = new DialogHost();
        var dialog = new ArchiveDeleteDialogViewModel("Pay rent");
        var result = host.ShowAsync(dialog);

        dialog.ArchiveCommand.Execute(null);

        Assert.AreEqual(ArchiveDeleteChoice.Archive, result.Result);
        Assert.AreEqual("Pay rent", dialog.ItemTitle);
        Assert.IsFalse(host.IsOpen);
    }

    [TestMethod, TestCategory("Unit")]
    public void Delete_CompletesWithDelete()
    {
        var host = new DialogHost();
        var dialog = new ArchiveDeleteDialogViewModel("Pay rent");
        var result = host.ShowAsync(dialog);

        dialog.DeleteCommand.Execute(null);

        Assert.AreEqual(ArchiveDeleteChoice.Delete, result.Result);
    }

    [TestMethod, TestCategory("Unit")]
    public void Cancel_CompletesWithCancel()
    {
        var host = new DialogHost();
        var dialog = new ArchiveDeleteDialogViewModel("Pay rent");
        var result = host.ShowAsync(dialog);

        dialog.CancelCommand.Execute(null);

        Assert.AreEqual(ArchiveDeleteChoice.Cancel, result.Result);
    }

    [TestMethod, TestCategory("Unit")]
    public void DefaultResult_IsCancel()
    {
        Assert.AreEqual(ArchiveDeleteChoice.Cancel, Activator.CreateInstance<ArchiveDeleteChoice>(), "the zero value is Cancel");
        Assert.AreEqual(ArchiveDeleteChoice.Cancel, Enum.GetValues<ArchiveDeleteChoice>()[0], "Cancel is the first member");
    }

    [TestMethod, TestCategory("Unit")]
    public void CompletesOnce()
    {
        var host = new DialogHost();
        var dialog = new ArchiveDeleteDialogViewModel("Pay rent");
        var result = host.ShowAsync(dialog);

        dialog.ArchiveCommand.Execute(null);
        dialog.DeleteCommand.Execute(null);
        dialog.CancelCommand.Execute(null);

        Assert.AreEqual(ArchiveDeleteChoice.Archive, result.Result, "the first choice wins");
    }
}
