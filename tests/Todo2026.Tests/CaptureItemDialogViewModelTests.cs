using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.Tests;

[TestClass]
public sealed class CaptureItemDialogViewModelTests
{
    [TestMethod, TestCategory("Unit")]
    public void EmptyTitle_CreateIsDisabled()
    {
        var dialog = new CaptureItemDialogViewModel { Title = "" };

        Assert.IsFalse(dialog.CreateCommand.CanExecute(null));
    }

    [TestMethod, TestCategory("Unit")]
    public void WhitespaceTitle_CreateIsDisabled()
    {
        var dialog = new CaptureItemDialogViewModel { Title = "   " };
        Assert.IsFalse(dialog.CreateCommand.CanExecute(null), "spaces");

        dialog.Title = "\t";
        Assert.IsFalse(dialog.CreateCommand.CanExecute(null), "tab");

        dialog.Title = " \t ";
        Assert.IsFalse(dialog.CreateCommand.CanExecute(null), "mixed");
    }

    [TestMethod, TestCategory("Unit")]
    public void TypingAVisibleCharacter_EnablesCreate_AndRaisesCanExecuteChanged()
    {
        var dialog = new CaptureItemDialogViewModel();
        var raised = 0;
        dialog.CreateCommand.CanExecuteChanged += (_, _) => raised++;

        dialog.Title = "a";

        Assert.IsTrue(dialog.CreateCommand.CanExecute(null));
        Assert.IsTrue(raised > 0);
    }

    [TestMethod, TestCategory("Unit")]
    public void VisibleCharacterWithSpaces_IsValid_AndKeptAsEntered()
    {
        var host = new DialogHost();
        var dialog = new CaptureItemDialogViewModel { Title = " a ", Description = " b " };
        var pending = host.ShowAsync(dialog);

        Assert.IsTrue(dialog.CreateCommand.CanExecute(null));
        dialog.CreateCommand.Execute(null);

        Assert.AreEqual(new CaptureItemResult(" a ", " b "), pending.Result);
    }

    [TestMethod, TestCategory("Unit")]
    public void LineBreaks_BecomeSingleSpaces()
    {
        var host = new DialogHost();
        var dialog = new CaptureItemDialogViewModel { Title = "Pay\r\nrent", Description = "x\ny\r\n\r\nz" };
        var pending = host.ShowAsync(dialog);

        dialog.CreateCommand.Execute(null);

        Assert.AreEqual(new CaptureItemResult("Pay rent", "x y z"), pending.Result);
    }

    [TestMethod, TestCategory("Unit")]
    public void CreateTwice_CompletesOnce()
    {
        var host = new DialogHost();
        var first = new CaptureItemDialogViewModel { Title = "one" };
        var firstPending = host.ShowAsync(first);
        first.CreateCommand.Execute(null);
        var second = new CaptureItemDialogViewModel { Title = "two" };
        var secondPending = host.ShowAsync(second);

        first.Title = "changed";
        first.CreateCommand.Execute(null);

        Assert.AreEqual(new CaptureItemResult("one", ""), firstPending.Result);
        Assert.AreSame(second, host.Current, "a late Create of the first dialog must not close the second one");
        Assert.IsFalse(secondPending.IsCompleted);
    }

    [TestMethod, TestCategory("Unit")]
    public void CancelAfterCreate_IsIgnored()
    {
        var host = new DialogHost();
        var dialog = new CaptureItemDialogViewModel { Title = "kept" };
        var pending = host.ShowAsync(dialog);
        dialog.CreateCommand.Execute(null);

        dialog.CancelCommand.Execute(null);

        Assert.AreEqual(new CaptureItemResult("kept", ""), pending.Result);
        Assert.IsTrue(dialog.IsCompleted);
    }

    [TestMethod, TestCategory("Unit")]
    public void CancelTwice_IsHarmless()
    {
        var host = new DialogHost();
        var first = new CaptureItemDialogViewModel { Title = "typed" };
        var firstPending = host.ShowAsync(first);
        first.CancelCommand.Execute(null);
        var second = new CaptureItemDialogViewModel();
        _ = host.ShowAsync(second);

        first.CancelCommand.Execute(null);

        Assert.IsNull(firstPending.Result);
        Assert.AreSame(second, host.Current, "a second Cancel of the first dialog must not close the second one");
    }

    [TestMethod, TestCategory("Unit")]
    public void Cancel_CompletesWithNull()
    {
        var host = new DialogHost();
        var dialog = new CaptureItemDialogViewModel { Title = "typed", Description = "more" };
        var pending = host.ShowAsync(dialog);

        dialog.CancelCommand.Execute(null);

        Assert.IsTrue(pending.IsCompletedSuccessfully);
        Assert.IsNull(pending.Result);
        Assert.IsFalse(host.IsOpen);
    }
}
