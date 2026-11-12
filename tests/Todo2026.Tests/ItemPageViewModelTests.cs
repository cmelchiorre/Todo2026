using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Domain;

namespace Todo2026.Tests;

[TestClass]
public sealed class ItemPageViewModelTests
{
    private static readonly DateOnly Today = new(2026, 11, 10);

    [TestMethod, TestCategory("Unit")]
    public void ExposesTitleAndDescription_ReadOnly()
    {
        var item = Item.Create("Pay rent", "Before the 5th", Today);

        var viewModel = new ItemPageViewModel(item, new PageNavigator());

        Assert.AreEqual(item.Id, viewModel.Id);
        Assert.AreEqual("Pay rent", viewModel.Title);
        Assert.AreEqual("Before the 5th", viewModel.Description);
        Assert.IsTrue(viewModel.HasDescription);
        Assert.IsNull(typeof(ItemPageViewModel).GetProperty(nameof(ItemPageViewModel.Title))!.SetMethod, "Title has no setter");
        Assert.IsNull(typeof(ItemPageViewModel).GetProperty(nameof(ItemPageViewModel.Description))!.SetMethod, "Description has no setter");
    }

    [TestMethod, TestCategory("Unit")]
    public void EmptyDescription_IsNotShown()
    {
        var viewModel = new ItemPageViewModel(Item.Create("Pay rent", "", Today), new PageNavigator());

        Assert.IsFalse(viewModel.HasDescription);
    }

    [TestMethod, TestCategory("Unit")]
    public void Close_RequestsCloseFromTheNavigator()
    {
        var navigator = new PageNavigator();
        var closes = 0;
        navigator.ItemCloseRequested += (_, _) => closes++;
        var viewModel = new ItemPageViewModel(Item.Create("Pay rent", "", Today), navigator);

        viewModel.CloseCommand.Execute(null);

        Assert.AreEqual(1, closes);
    }
}
