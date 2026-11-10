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
