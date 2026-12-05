using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.Tests;

[TestClass]
public sealed class DialogHostTests
{
    [TestMethod, TestCategory("Unit")]
    public void ShowAsync_SetsCurrentAndIsOpen()
    {
        var host = new DialogHost();
        var raised = new List<string?>();
        host.PropertyChanged += (_, args) => raised.Add(args.PropertyName);
        var dialog = new ArchiveDeleteDialogViewModel("x");

        _ = host.ShowAsync(dialog);

        Assert.AreSame(dialog, host.Current);
        Assert.IsTrue(host.IsOpen);
        CollectionAssert.Contains(raised, nameof(DialogHost.IsOpen));
    }

    [TestMethod, TestCategory("Unit")]
    public void Complete_ClosesAndReturnsTheResult()
    {
        var host = new DialogHost();
        var dialog = new ArchiveDeleteDialogViewModel("Pay rent");
        var pending = host.ShowAsync(dialog);

        dialog.ArchiveCommand.Execute(null);

        Assert.IsFalse(host.IsOpen);
        Assert.IsNull(host.Current);
        Assert.IsTrue(pending.IsCompletedSuccessfully);
        Assert.AreEqual(ArchiveDeleteChoice.Archive, pending.Result);
    }

    [TestMethod, TestCategory("Unit")]
    public void Cancel_ReturnsCancel()
    {
        var host = new DialogHost();
        var dialog = new ArchiveDeleteDialogViewModel("ignored");
        var pending = host.ShowAsync(dialog);

        dialog.CancelCommand.Execute(null);

        Assert.IsFalse(host.IsOpen);
        Assert.IsTrue(pending.IsCompletedSuccessfully);
        Assert.AreEqual(ArchiveDeleteChoice.Cancel, pending.Result);
    }

    [TestMethod, TestCategory("Unit")]
    public void SecondShowWhileOpen_Throws()
    {
        var host = new DialogHost();
        var first = new ArchiveDeleteDialogViewModel("x");
        _ = host.ShowAsync(first);

        Assert.ThrowsExactly<InvalidOperationException>(() => host.ShowAsync(new ArchiveDeleteDialogViewModel("x")));

        Assert.AreSame(first, host.Current);
    }
}
