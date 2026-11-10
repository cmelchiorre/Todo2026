using LiteDB;
using Todo2026.App.ViewModels;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class BacklogPageViewModelTests
{
    [TestMethod, TestCategory("Unit")]
    public void EmptyStore_ShowsEmptyState_AndCreatesNoOrderingDocument()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            var database = startup.Database!;
            var viewModel = new BacklogPageViewModel(new BacklogRepository(database));

            Assert.IsTrue(viewModel.IsEmpty);
            Assert.AreEqual(0, database.GetCollection(StoreCollections.BacklogOrder).Count());
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }
}
