using System.IO;
using LiteDB;
using Todo2026.Core.Settings;
using Todo2026.Core.Startup;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Start APPLICATION 3b: every way the Data Path can be unavailable gives its own plain cause and changes nothing on disk.
[TestClass]
public sealed class DataStoreUnavailableTests
{
    private const string AppDataFolder = "appdata";

    [TestMethod, TestCategory("Unit")]
    public void MissingConfiguredFolder_IsUnavailable_NamesPathAndCause_CreatesNothing()
    {
        using var root = new TempFolder();
        var dataPath = root.Combine("gone", "Data");
        var (locator, baseDirectory) = Setup(root, dataPath);
        var before = DirectorySnapshot.Capture(root.Path);

        var result = new StartupCoordinator(locator, baseDirectory).Run();

        AssertUnavailable(result, StoreFailure.FolderMissing, dataPath);
        before.AssertEqual(DirectorySnapshot.Capture(root.Path));
        Assert.IsFalse(Directory.Exists(Path.Combine(baseDirectory, "Data")));
    }

    [TestMethod, TestCategory("Unit")]
    public void PathIsAFile_IsUnavailable_WithNotAFolderCause()
    {
        using var root = new TempFolder();
        var file = root.Combine("notes.txt");
        File.WriteAllText(file, "not a folder", new System.Text.UTF8Encoding(false));
        var (locator, baseDirectory) = Setup(root, file);
        var before = DirectorySnapshot.Capture(root.Path);

        var result = new StartupCoordinator(locator, baseDirectory).Run();

        AssertUnavailable(result, StoreFailure.NotAFolder, file);
        before.AssertEqual(DirectorySnapshot.Capture(root.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void MissingDrive_IsUnavailable_WithFolderMissingCause()
    {
        var freeDrive = FindFreeDriveRoot();
        if (freeDrive is null)
        {
            Assert.Inconclusive("no free drive letter");
        }

        using var root = new TempFolder();
        var dataPath = Path.Combine(freeDrive, "Todo2026", "Data");
        var (locator, baseDirectory) = Setup(root, dataPath);
        var before = DirectorySnapshot.Capture(root.Path);

        var result = new StartupCoordinator(locator, baseDirectory).Run();

        AssertUnavailable(result, StoreFailure.FolderMissing, dataPath);
        before.AssertEqual(DirectorySnapshot.Capture(root.Path));
        Assert.IsFalse(Directory.Exists(freeDrive));
    }

    [TestMethod, TestCategory("Unit")]
    public void DamagedDataFile_IsUnavailable_BytesUnchanged_NoExtraFile()
    {
        using var root = new TempFolder();
        var dataFolder = root.Combine("data");
        Directory.CreateDirectory(dataFolder);
        var dbPath = Path.Combine(dataFolder, StoreFile.FileName);
        var garbage = new byte[8192];
        new Random(20261110).NextBytes(garbage);
        File.WriteAllBytes(dbPath, garbage);
        var (locator, baseDirectory) = Setup(root, dataFolder);
        var before = DirectorySnapshot.Capture(root.Path);

        var result = new StartupCoordinator(locator, baseDirectory).Run();

        AssertUnavailable(result, StoreFailure.Damaged, dataFolder);
        CollectionAssert.AreEqual(garbage, File.ReadAllBytes(dbPath));
        before.AssertEqual(DirectorySnapshot.Capture(root.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void DataFileInUse_IsUnavailable_WithInUseCause_AndHolderKeepsItsData()
    {
        using var root = new TempFolder();
        var dataFolder = root.Combine("data");
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid() };
        using (var seed = StoreFile.OpenOrCreate(dataFolder, mayCreateFolder: true))
        {
            new BacklogRepository(seed.Database!).SaveCurrentOrdering(ids);
        }

        using var holder = StoreFile.Open(Path.Combine(dataFolder, StoreFile.FileName));
        var (locator, baseDirectory) = Setup(root, dataFolder);
        var before = DirectorySnapshot.Capture(root.Path);

        var result = new StartupCoordinator(locator, baseDirectory).Run();

        AssertUnavailable(result, StoreFailure.InUse, dataFolder);
        before.AssertEqual(DirectorySnapshot.Capture(root.Path));
        CollectionAssert.AreEqual(ids, new BacklogRepository(holder).GetCurrentOrdering().ToArray());
    }

    [TestMethod, TestCategory("Unit")]
    public void ReadOnlyDataFile_IsUnavailable_WithNoPermissionCause_AttributeAndBytesUnchanged()
    {
        using var root = new TempFolder();
        var dataFolder = root.Combine("data");
        using (StoreFile.OpenOrCreate(dataFolder, mayCreateFolder: true))
        {
        }

        var dbPath = Path.Combine(dataFolder, StoreFile.FileName);
        File.SetAttributes(dbPath, FileAttributes.ReadOnly);
        try
        {
            var (locator, baseDirectory) = Setup(root, dataFolder);
            var bytesBefore = File.ReadAllBytes(dbPath);
            var before = DirectorySnapshot.Capture(root.Path);

            var result = new StartupCoordinator(locator, baseDirectory).Run();

            AssertUnavailable(result, StoreFailure.NoPermission, dataFolder);
            Assert.IsTrue(File.GetAttributes(dbPath).HasFlag(FileAttributes.ReadOnly));
            CollectionAssert.AreEqual(bytesBefore, File.ReadAllBytes(dbPath));
            before.AssertEqual(DirectorySnapshot.Capture(root.Path));
        }
        finally
        {
            File.SetAttributes(dbPath, FileAttributes.Normal);
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void NewerDataFile_IsUnavailable_WithNewerVersionCause_BytesUnchanged()
    {
        using var root = new TempFolder();
        var dataFolder = root.Combine("data");
        var dbPath = Path.Combine(dataFolder, StoreFile.FileName);
        Directory.CreateDirectory(dataFolder);
        using (var database = StoreFile.Open(dbPath))
        {
            database.UserVersion = StoreFile.SchemaVersion + 1;
        }

        var (locator, baseDirectory) = Setup(root, dataFolder);
        var bytesBefore = File.ReadAllBytes(dbPath);
        var before = DirectorySnapshot.Capture(root.Path);

        var result = new StartupCoordinator(locator, baseDirectory).Run();

        AssertUnavailable(result, StoreFailure.NewerVersion, dataFolder);
        CollectionAssert.AreEqual(bytesBefore, File.ReadAllBytes(dbPath));
        before.AssertEqual(DirectorySnapshot.Capture(root.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void ForeignDataFile_WithCollectionsAndNoVersion_IsUnavailable_WithDamagedCause_BytesUnchanged()
    {
        using var root = new TempFolder();
        var dataFolder = root.Combine("data");
        var dbPath = Path.Combine(dataFolder, StoreFile.FileName);
        Directory.CreateDirectory(dataFolder);
        using (var database = StoreFile.Open(dbPath))
        {
            database.GetCollection("foreign").Insert(new BsonDocument { ["x"] = 1 });
        }

        var (locator, baseDirectory) = Setup(root, dataFolder);
        var bytesBefore = File.ReadAllBytes(dbPath);
        var before = DirectorySnapshot.Capture(root.Path);

        var result = new StartupCoordinator(locator, baseDirectory).Run();

        AssertUnavailable(result, StoreFailure.Damaged, dataFolder);
        CollectionAssert.AreEqual(bytesBefore, File.ReadAllBytes(dbPath));
        before.AssertEqual(DirectorySnapshot.Capture(root.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void FirstRunCannotCreateDefaultFolder_IsUnavailable_WithCannotCreateCause_OnlySettingsAppear()
    {
        using var root = new TempFolder();
        var blocker = root.Combine("blocker");
        File.WriteAllText(blocker, "a file, not a folder", new System.Text.UTF8Encoding(false));
        var baseDirectory = Path.Combine(blocker, "base");
        var locator = new SettingsLocator(root.Combine(AppDataFolder));
        var before = DirectorySnapshot.Capture(root.Path, AppDataFolder);

        var result = new StartupCoordinator(locator, baseDirectory).Run();

        Assert.AreEqual(StoreStatus.Unavailable, result.Status);
        Assert.IsTrue(result.IsFirstRun);
        Assert.IsTrue(result.UnavailableCause!.StartsWith(StoreFailure.CannotCreate, StringComparison.Ordinal), result.UnavailableCause);
        Assert.AreEqual(1, result.Notices.Count);
        Assert.AreEqual("Data Path unavailable", result.Notices[0].Title);
        Assert.IsTrue(File.Exists(locator.SettingsFilePath), "only the first-run settings.yaml may be created");
        before.AssertEqual(DirectorySnapshot.Capture(root.Path, AppDataFolder));
    }

    // A settings.yaml naming dataPath, the executable folder stand-in, and the snapshot base.
    private static (SettingsLocator Locator, string BaseDirectory) Setup(TempFolder root, string dataPath)
    {
        var baseDirectory = root.Combine("base");
        Directory.CreateDirectory(baseDirectory);
        var locator = new SettingsLocator(root.Combine(AppDataFolder));
        var written = SettingsFile.CreateNew(locator.SettingsFilePath, dataPath);
        Assert.AreEqual(SettingsWriteOutcome.Created, written.Outcome);
        return (locator, baseDirectory);
    }

    private static void AssertUnavailable(StartupResult result, string cause, string dataPath)
    {
        Assert.AreEqual(StoreStatus.Unavailable, result.Status);
        Assert.IsNull(result.Database);
        Assert.AreEqual(cause, result.UnavailableCause);
        Assert.AreEqual(1, result.Notices.Count, "exactly one notice");
        var notice = result.Notices[0];
        Assert.AreEqual("Data Path unavailable", notice.Title);
        Assert.IsTrue(notice.Detail.Contains(Path.GetFullPath(dataPath), StringComparison.OrdinalIgnoreCase), notice.Detail);
        Assert.IsTrue(notice.Detail.Contains(cause, StringComparison.Ordinal), notice.Detail);
        Assert.IsFalse(notice.Detail.Contains("   at ", StringComparison.Ordinal));
        Assert.IsFalse(notice.Detail.Contains("Exception", StringComparison.Ordinal));
    }

    private static string? FindFreeDriveRoot()
    {
        var used = DriveInfo.GetDrives().Select(drive => char.ToUpperInvariant(drive.Name[0])).ToHashSet();
        for (var letter = 'Z'; letter >= 'D'; letter--)
        {
            if (!used.Contains(letter))
            {
                return letter + @":\";
            }
        }

        return null;
    }
}
