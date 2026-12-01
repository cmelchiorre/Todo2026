using System.IO;
using System.Reflection;
using LiteDB;
using Todo2026.App.ViewModels;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class ArchitectureTests
{
    private static readonly string[] ExpectedOffenders = ["StoreFile.cs"];
    private static readonly string[] ExpectedRepositoryDeleters = ["ArchiveService.cs", "BacklogService.cs", "ItemRepository.cs"];
    private static readonly string[] ExpectedServiceDeleters = ["BacklogPageViewModel.cs", "BacklogService.cs"];
    private static readonly string[] ExpectedExportDeleters = ["ArchivePageViewModel.Export.cs", "ArchiveService.cs"];

    [TestMethod, TestCategory("Unit")]
    public void OnlyStoreFile_ConstructsTheDatabase()
    {
        var sourceRoot = Path.Combine(RepoRoot.Find(), "src");
        var offenders = Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                        && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(path => File.ReadAllText(path).Contains("new LiteDatabase(", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        CollectionAssert.AreEqual(ExpectedOffenders, offenders);
    }

    // STORE-05: an ITEM is deleted only by an explicit USER choice, on two user paths: the Delete choice on the BACKLOG and the
    // export that deletes the exported ITEMs (entity-model 3.1). The store's Delete is called by BacklogService and ArchiveService
    // alone; the BACKLOG service's DeletePermanently only by the BACKLOG page's Delete branch, once; the ARCHIVE service's
    // DeleteExported only by the export flow of the ARCHIVE page, once.
    [TestMethod, TestCategory("Unit")]
    public void ItemDeletion_HasExactlyOneUserPath()
    {
        var sourceRoot = Path.Combine(RepoRoot.Find(), "src");
        var files = Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                        && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Select(path => (Name: Path.GetFileName(path), Text: File.ReadAllText(path)))
            .ToList();

        var repositoryDeleters = files
            .Where(file => file.Text.Contains("ItemRepository", StringComparison.Ordinal) && file.Text.Contains(".Delete(", StringComparison.Ordinal))
            .Select(file => file.Name)
            .Order(StringComparer.Ordinal)
            .ToList();
        CollectionAssert.AreEqual(ExpectedRepositoryDeleters, repositoryDeleters);

        var serviceDeleters = files
            .Where(file => file.Text.Contains("DeletePermanently(", StringComparison.Ordinal))
            .Select(file => file.Name)
            .Order(StringComparer.Ordinal)
            .ToList();
        CollectionAssert.AreEqual(ExpectedServiceDeleters, serviceDeleters);

        var page = files.Single(file => file.Name == "BacklogPageViewModel.cs").Text;
        Assert.AreEqual(1, page.Split("DeletePermanently(").Length - 1, "exactly one call site in the page view model");

        var exportDeleters = files
            .Where(file => file.Text.Contains("DeleteExported(", StringComparison.Ordinal))
            .Select(file => file.Name)
            .Order(StringComparer.Ordinal)
            .ToList();
        CollectionAssert.AreEqual(ExpectedExportDeleters, exportDeleters);

        var export = files.Single(file => file.Name == "ArchivePageViewModel.Export.cs").Text;
        Assert.AreEqual(1, export.Split("DeleteExported(").Length - 1, "exactly one call site in the export flow");
    }

    [TestMethod, TestCategory("Unit")]
    public void Repositories_ReceiveTheDatabaseByConstructor()
    {
        var repositories = typeof(BacklogRepository).Assembly.GetTypes()
            .Where(type => type.Namespace == "Todo2026.Core.Storage" && type.IsPublic && type.Name.EndsWith("Repository", StringComparison.Ordinal))
            .ToList();

        Assert.IsTrue(repositories.Count >= 3, "expected the item, tag and backlog repositories");
        foreach (var repository in repositories)
        {
            var constructors = repository.GetConstructors();
            Assert.AreEqual(1, constructors.Length, repository.Name);
            Assert.AreEqual(typeof(LiteDatabase), constructors[0].GetParameters().Single().ParameterType, repository.Name);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void ViewModels_DoNotUseAServiceLocator()
    {
        var serviceProvider = typeof(IServiceProvider);
        var viewModels = typeof(BacklogPageViewModel).Assembly.GetTypes()
            .Where(type => type.Namespace == "Todo2026.App.ViewModels");

        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        foreach (var viewModel in viewModels)
        {
            foreach (var constructor in viewModel.GetConstructors(All))
            {
                Assert.IsFalse(constructor.GetParameters().Any(p => p.ParameterType == serviceProvider), viewModel.Name);
            }

            var memberTypes = viewModel.GetFields(All).Select(f => f.FieldType)
                .Concat(viewModel.GetProperties(All).Select(p => p.PropertyType));
            Assert.IsFalse(memberTypes.Any(t => t == serviceProvider), viewModel.Name);
        }
    }
}
