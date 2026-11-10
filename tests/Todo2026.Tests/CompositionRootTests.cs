using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Todo2026.App;
using Todo2026.App.ViewModels;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class CompositionRootTests
{
    [TestMethod, TestCategory("Unit")]
    public void Ready_RegistersTheStartupLiteDatabaseAsTheOnlyInstance()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            using var provider = CompositionRoot.Build(startup);

            var first = provider.GetRequiredService<LiteDatabase>();
            var second = provider.GetRequiredService<LiteDatabase>();

            Assert.AreSame(startup.Database, first);
            Assert.AreSame(first, second);
            Assert.IsNotNull(provider.GetRequiredService<BacklogPageViewModel>());
        }
        finally
        {
            startup.Database?.Dispose();
        }
    }
}
