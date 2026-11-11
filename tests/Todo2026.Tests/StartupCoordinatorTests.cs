using System.IO;
using System.Text;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class StartupCoordinatorTests
{
    [TestMethod, TestCategory("Unit")]
    public void FirstRun_CreatesSettingsFileAndEmptyStoreAtDefaultDataPath()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);

        var result = new StartupCoordinator(locator, baseDirectory.Path).Run();
        try
        {
            Assert.AreEqual(StoreStatus.Ready, result.Status);
            Assert.IsTrue(result.IsFirstRun);
            Assert.AreEqual(0, result.Notices.Count);
            StringAssert.Contains(File.ReadAllText(locator.SettingsFilePath), "dataPath: Data");
            Assert.IsTrue(File.Exists(Path.Combine(baseDirectory.Path, "Data", StoreFile.FileName)));
            Assert.AreEqual(StoreFile.SchemaVersion, result.Database!.UserVersion);
        }
        finally
        {
            result.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void SecondRun_ReusesSettingsAndStoreUnchanged()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };

        var first = new StartupCoordinator(locator, baseDirectory.Path).Run();
        new BacklogRepository(first.Database!).SaveCurrentOrdering(ids);
        first.Database!.Dispose();
        var settingsBytes = File.ReadAllBytes(locator.SettingsFilePath);

        var second = new StartupCoordinator(locator, baseDirectory.Path).Run();
        try
        {
            CollectionAssert.AreEqual(settingsBytes, File.ReadAllBytes(locator.SettingsFilePath));
            Assert.IsFalse(second.IsFirstRun);
            Assert.AreEqual(StoreFile.SchemaVersion, second.Database!.UserVersion);
            CollectionAssert.AreEqual(ids, new BacklogRepository(second.Database).GetCurrentOrdering().ToArray());
        }
        finally
        {
            second.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void MissingConfiguredFolder_IsUnavailable_AndCreatesNothing()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        var gone = Path.Combine(baseDirectory.Path, "parent", "gone");
        Directory.CreateDirectory(locator.SettingsDirectory);
        File.WriteAllText(locator.SettingsFilePath, "dataPath: " + gone + "\n", new UTF8Encoding(false));

        var result = new StartupCoordinator(locator, baseDirectory.Path).Run();

        Assert.AreEqual(StoreStatus.Unavailable, result.Status);
        Assert.IsFalse(result.IsFirstRun);
        Assert.IsFalse(Directory.Exists(gone));
        Assert.IsFalse(Directory.Exists(Path.Combine(baseDirectory.Path, "parent")));
        Assert.IsFalse(File.Exists(Path.Combine(baseDirectory.Path, "Data", StoreFile.FileName)));
    }

    [TestMethod, TestCategory("Unit")]
    public void InvalidSettings_UsesDefaultPath_WithOneNotice_AndLeavesFileUnchanged()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        Directory.CreateDirectory(locator.SettingsDirectory);
        File.WriteAllText(locator.SettingsFilePath, "::: not yaml", new UTF8Encoding(false));
        var bytesBefore = File.ReadAllBytes(locator.SettingsFilePath);

        var result = new StartupCoordinator(locator, baseDirectory.Path).Run();
        try
        {
            Assert.AreEqual(StoreStatus.Ready, result.Status);
            Assert.AreEqual(Path.Combine(baseDirectory.Path, "Data"), result.DataPath);
            Assert.AreEqual(1, result.Notices.Count);
            StringAssert.Contains(result.Notices[0].Detail, locator.SettingsFilePath);
            CollectionAssert.AreEqual(bytesBefore, File.ReadAllBytes(locator.SettingsFilePath));
        }
        finally
        {
            result.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void CopiedDataFolder_OpensFromNewLocation_WithSameOrdering()
    {
        using var appDataA = new TempFolder();
        using var baseA = new TempFolder();
        using var copyRoot = new TempFolder();
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        var first = new StartupCoordinator(new SettingsLocator(appDataA.Path), baseA.Path).Run();
        new BacklogRepository(first.Database!).SaveCurrentOrdering(ids);
        first.Database!.Dispose();

        var copiedFolder = copyRoot.Combine("moved", "Data");
        Directory.CreateDirectory(copiedFolder);
        File.Copy(Path.Combine(baseA.Path, "Data", StoreFile.FileName), Path.Combine(copiedFolder, StoreFile.FileName));

        var appDataB = new TempFolder();
        try
        {
            var locatorB = new SettingsLocator(appDataB.Path);
            Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(locatorB.SettingsFilePath, copiedFolder).Outcome);

            var second = new StartupCoordinator(locatorB, baseA.Path).Run();
            try
            {
                Assert.AreEqual(StoreStatus.Ready, second.Status);
                CollectionAssert.AreEqual(ids, new BacklogRepository(second.Database!).GetCurrentOrdering().ToArray());
            }
            finally
            {
                second.Database?.Dispose();
            }
        }
        finally
        {
            appDataB.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void CurrentDirectory_DoesNotChangeResolvedDataPath()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        using var unrelated = new TempFolder();
        var originalDirectory = Environment.CurrentDirectory;
        StartupResult? result = null;
        try
        {
            Environment.CurrentDirectory = unrelated.Path;
            result = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();

            Assert.AreEqual(Path.Combine(baseDirectory.Path, "Data"), result.DataPath);
            Assert.IsFalse(File.Exists(Path.Combine(unrelated.Path, "Data", StoreFile.FileName)));
        }
        finally
        {
            result?.Database?.Dispose();
            Environment.CurrentDirectory = originalDirectory;
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void InvalidSettings_NoticeNamesSettingsFileAndProblem()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        Directory.CreateDirectory(locator.SettingsDirectory);
        File.WriteAllText(locator.SettingsFilePath, "dataPath: 'C:\\CON\\x'\n", new UTF8Encoding(false));

        var result = new StartupCoordinator(locator, baseDirectory.Path).Run();
        try
        {
            Assert.AreEqual(1, result.Notices.Count);
            Assert.AreEqual("Settings could not be read", result.Notices[0].Title);
            StringAssert.Contains(result.Notices[0].Detail, locator.SettingsFilePath);
            StringAssert.Contains(result.Notices[0].Detail, "reserved");
            StringAssert.Contains(result.Notices[0].Detail, Path.Combine(baseDirectory.Path, "Data"));
        }
        finally
        {
            result.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Locked_SettingsHeldByAnotherProgram_UsesDefaultPath_AndDoesNotWrite()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var locator = new SettingsLocator(appData.Path);
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(locator.SettingsFilePath, "Data").Outcome);
        var before = File.ReadAllBytes(locator.SettingsFilePath);

        StartupResult result;
        using (new FileStream(locator.SettingsFilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            result = new StartupCoordinator(locator, baseDirectory.Path).Run();
        }

        try
        {
            Assert.AreEqual(StoreStatus.Ready, result.Status);
            Assert.AreEqual(1, result.Notices.Count);
            Assert.AreEqual("Settings could not be read", result.Notices[0].Title);
            Assert.AreEqual(Path.Combine(baseDirectory.Path, "Data"), result.DataPath);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(locator.SettingsFilePath));
        }
        finally
        {
            result.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void FirstRun_SettingsCannotBeSaved_NoticesAndContinuesOnDefaultPath()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        // A plain file named Todo2026 blocks the settings folder.
        var blocker = Path.Combine(appData.Path, "Todo2026");
        File.WriteAllText(blocker, "not a folder", new UTF8Encoding(false));
        var before = File.ReadAllBytes(blocker);

        var result = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        try
        {
            Assert.AreEqual(StoreStatus.Ready, result.Status);
            Assert.IsTrue(result.IsFirstRun);
            Assert.AreEqual(1, result.Notices.Count);
            Assert.AreEqual("Settings could not be saved", result.Notices[0].Title);
            Assert.AreEqual(Path.Combine(baseDirectory.Path, "Data"), result.DataPath);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(blocker));
        }
        finally
        {
            result.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void NoticeWording_NeverShowsStackTracesExceptionNamesOrExclamations()
    {
        string[] variants =
        [
            "",
            "::: not yaml",
            "dataPath: 'C:\\CON\\x'\n",
            "dataPath:\n",
            "dataPath: Data\nlanguage: en\n",
        ];

        foreach (var content in variants)
        {
            using var appData = new TempFolder();
            using var baseDirectory = new TempFolder();
            var locator = new SettingsLocator(appData.Path);
            Directory.CreateDirectory(locator.SettingsDirectory);
            File.WriteAllText(locator.SettingsFilePath, content, new UTF8Encoding(false));

            var result = new StartupCoordinator(locator, baseDirectory.Path).Run();
            try
            {
                foreach (var notice in result.Notices)
                {
                    AssertPlainWording(notice.Title);
                    AssertPlainWording(notice.Detail);
                }
            }
            finally
            {
                result.Database?.Dispose();
            }
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void DegradeToUnavailable_KeepsPathAndCause_AndHasNoDatabase()
    {
        using var appData = new TempFolder();
        using var baseDirectory = new TempFolder();
        var startup = new StartupCoordinator(new SettingsLocator(appData.Path), baseDirectory.Path).Run();
        startup.Database!.Dispose();

        var degraded = StartupCoordinator.DegradeToUnavailable(startup, StoreFailure.Damaged);

        Assert.AreEqual(StoreStatus.Unavailable, degraded.Status);
        Assert.IsNull(degraded.Database);
        Assert.AreEqual(StoreFailure.Damaged, degraded.UnavailableCause);
        Assert.AreEqual(startup.DataPath, degraded.DataPath);
        Assert.AreEqual("Data Path unavailable", degraded.Notices[^1].Title);
        StringAssert.Contains(degraded.Notices[^1].Detail, StoreFailure.Damaged);
        StringAssert.Contains(degraded.Notices[^1].Detail, startup.DataPath);
    }

    private static void AssertPlainWording(string text)
    {
        Assert.IsFalse(text.Contains("   at ", StringComparison.Ordinal), text);
        Assert.IsFalse(text.Contains("Exception", StringComparison.Ordinal), text);
        Assert.IsFalse(text.Contains('!'), text);
    }
}
