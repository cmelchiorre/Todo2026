using System.IO;
using LiteDB;
using Todo2026.App.Services;
using Todo2026.Core.Links;
using Todo2026.Core.Settings;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// D-27 steps 2-5 without the UI: copy with streams into CreateNew targets, verify, roll back exactly what the copy created,
// delete the old data by explicit paths only. Every folder is a temp folder with a real store.
[TestClass]
public sealed class DataPathMoverTests
{
    private const string ManagedFile = @"Files\2026\11\note-a.docx";

    [TestMethod, TestCategory("Unit")]
    public void Copy_CreatesTheSameRelativeFiles_WithEqualSizes_AndLeavesAnUnrelatedTargetFile()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: true);
        var target = root.Combine("new");
        Directory.CreateDirectory(target);
        var unrelated = Path.Combine(target, "notes.txt");
        File.WriteAllText(unrelated, "the USER's own file");
        var unrelatedWrittenAt = File.GetLastWriteTimeUtc(unrelated);

        var copy = DataPathMover.Copy(old, target);

        string[] expected = [StoreFile.FileName, StoreFile.LogFileName, ManagedFile];
        CollectionAssert.AreEquivalent(expected.Select(relative => Path.Combine(target, relative)).ToList(), copy.CreatedFiles.ToList());
        foreach (var relative in expected)
        {
            CollectionAssert.AreEqual(File.ReadAllBytes(Path.Combine(old, relative)), File.ReadAllBytes(Path.Combine(target, relative)), relative);
        }

        CollectionAssert.AreEquivalent(
            new[] { Path.Combine(target, "Files"), Path.Combine(target, "Files", "2026"), Path.Combine(target, "Files", "2026", "11") },
            copy.CreatedFolders.ToList(),
            "every folder the copy created is recorded");
        Assert.AreEqual("the USER's own file", File.ReadAllText(unrelated));
        Assert.AreEqual(unrelatedWrittenAt, File.GetLastWriteTimeUtc(unrelated), "an unrelated file in the target is untouched");
        Assert.IsTrue(File.Exists(Path.Combine(old, StoreFile.FileName)), "the copy never removes anything at the old location");
    }

    [TestMethod, TestCategory("Unit")]
    public void Verify_PassesForACompleteCopy()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        var target = root.Combine("new");
        Directory.CreateDirectory(target);

        var copy = DataPathMover.Copy(old, target);
        DataPathMover.Verify(old, target, copy);

        Assert.AreEqual(2, copy.CreatedFiles.Count);
        Assert.AreEqual(2, Directory.GetFiles(target, "*", SearchOption.AllDirectories).Length, "verification leaves no file behind");
    }

    // WR-02: a copy of the right size with other content is not verified.
    [TestMethod, TestCategory("Unit")]
    public void Verify_FailsForACopyOfTheSameSizeWithOtherContent()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        var target = root.Combine("new");
        Directory.CreateDirectory(target);
        var copy = DataPathMover.Copy(old, target);
        var damaged = Path.Combine(target, ManagedFile);
        var bytes = File.ReadAllBytes(damaged);
        bytes[^1] ^= 0xFF;
        File.WriteAllBytes(damaged, bytes);

        var failure = Assert.ThrowsExactly<DataPathMoveException>(() => DataPathMover.Verify(old, target, copy));

        Assert.AreEqual(DataPathMover.VerifyFailedCause, failure.Cause);
    }

    [TestMethod, TestCategory("Unit")]
    public void DeleteOld_RemovesTheStore_TheLog_AndTheFilesTree_AndLeavesOtherFiles()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: true);
        var readme = Path.Combine(old, "readme.txt");
        File.WriteAllText(readme, "kept");

        var leftOnDisk = CopyThenDeleteOld(root, old);

        Assert.AreEqual(0, leftOnDisk.Count);
        Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.FileName)));
        Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.LogFileName)));
        Assert.IsFalse(Directory.Exists(Path.Combine(old, "Files")), "the emptied Files tree is removed");
        Assert.AreEqual("kept", File.ReadAllText(readme), "a file the application did not create stays");
    }

    // 5a: a managed file that cannot be read stops the copy; Partial names what was already created, and the rollback leaves
    // the target exactly as it was, including the USER's own file.
    [TestMethod, TestCategory("Unit")]
    public void Copy_OfALockedFile_Throws_WithThePartialCopy_AndRollbackRestoresTheTarget()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        var target = root.Combine("new");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "notes.txt"), "the USER's own file");
        var before = DirectorySnapshot.Capture(target);

        DataPathMoveException failure;
        using (new FileStream(Path.Combine(old, ManagedFile), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            failure = Assert.ThrowsExactly<DataPathMoveException>(() => DataPathMover.Copy(old, target));
        }

        CollectionAssert.Contains(failure.Partial.CreatedFiles.ToList(), Path.Combine(target, StoreFile.FileName), "the store was copied before the failure");
        CollectionAssert.DoesNotContain(failure.Partial.CreatedFiles.ToList(), Path.Combine(target, ManagedFile), "a file that was never opened is not listed");
        Assert.AreEqual(StoreFailure.InUse, failure.Cause);

        var leftOnDisk = DataPathMover.Rollback(failure.Partial);

        Assert.AreEqual(0, leftOnDisk.Count);
        before.AssertEqual(DirectorySnapshot.Capture(target));
    }

    // 5a: a created file the rollback cannot delete is returned with its full path; the other created files are deleted.
    [TestMethod, TestCategory("Unit")]
    public void Rollback_OfAHeldCopiedFile_ReturnsItsFullPath_AndDeletesTheRest()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        var target = root.Combine("new");
        Directory.CreateDirectory(target);
        var copy = DataPathMover.Copy(old, target);
        var held = Path.Combine(target, ManagedFile);

        IReadOnlyList<string> leftOnDisk;
        using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            leftOnDisk = DataPathMover.Rollback(copy);
        }

        CollectionAssert.AreEqual(new[] { held }, leftOnDisk.ToList());
        Assert.IsFalse(File.Exists(Path.Combine(target, StoreFile.FileName)));
    }

    // SETT-02 empty edge: a store with data whose Files folder is missing or empty moves only the store, and the copy creates no
    // Files folder in the target.
    [TestMethod, TestCategory("Unit")]
    [DataRow(false, DisplayName = "no Files folder")]
    [DataRow(true, DisplayName = "empty Files tree")]
    public void Copy_OfAStoreWithoutManagedFiles_CopiesOnlyTheStore_AndCreatesNoFilesFolder(bool withEmptyFilesTree)
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        File.Delete(Path.Combine(old, ManagedFile));
        if (!withEmptyFilesTree)
        {
            Directory.Delete(Path.Combine(old, "Files"), recursive: true);
        }

        var target = root.Combine("new");
        Directory.CreateDirectory(target);

        var copy = DataPathMover.Copy(old, target);
        DataPathMover.Verify(old, target, copy);

        CollectionAssert.AreEqual(new[] { Path.Combine(target, StoreFile.FileName) }, copy.CreatedFiles.ToList());
        Assert.AreEqual(0, copy.CreatedFolders.Count);
        Assert.IsFalse(Directory.Exists(Path.Combine(target, "Files")), "no Files folder is created in the target");
    }

    // Pitfall 22: with the parent of the old Data Path as the new one, the deletion takes only the old store, its log and the
    // old Files tree, by explicit path. The moved store in the parent, the USER's files in both folders and the old folder stay.
    [TestMethod, TestCategory("Unit")]
    public void DeleteOld_WhenTheNewDataPathIsTheParent_RemovesOnlyTheOldStoreAndFilesTree()
    {
        using var root = new TempFolder();
        var parent = root.Combine("parent");
        var old = SeedDataFolder(Path.Combine(parent, "Data"), withLog: true);
        File.WriteAllText(Path.Combine(old, "notes.txt"), "the USER's own file");
        File.WriteAllText(Path.Combine(parent, "other.txt"), "another file of the USER");

        var copy = DataPathMover.Copy(old, parent);
        var leftOnDisk = DataPathMover.DeleteOld(old, parent, copy);

        Assert.AreEqual(0, leftOnDisk.Count);
        Assert.AreEqual(3, copy.CreatedFiles.Count);
        foreach (var created in copy.CreatedFiles)
        {
            Assert.IsTrue(File.Exists(created), "the moved data in the parent stays: " + created);
        }

        Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.FileName)));
        Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.LogFileName)));
        Assert.IsFalse(Directory.Exists(Path.Combine(old, "Files")));
        Assert.AreEqual("the USER's own file", File.ReadAllText(Path.Combine(old, "notes.txt")), "the old folder and its other files stay");
        Assert.AreEqual("another file of the USER", File.ReadAllText(Path.Combine(parent, "other.txt")));
    }

    // D-27 step 5 failure: a file that cannot be deleted is returned with its full path; everything else is deleted.
    [TestMethod, TestCategory("Unit")]
    public void DeleteOld_OfALockedManagedFile_ReturnsItsFullPath_AndDeletesTheRest()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        var locked = Path.Combine(old, ManagedFile);
        var target = root.Combine("new");
        Directory.CreateDirectory(target);
        var copy = DataPathMover.Copy(old, target);

        IReadOnlyList<string> leftOnDisk;
        using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            leftOnDisk = DataPathMover.DeleteOld(old, target, copy);
        }

        CollectionAssert.AreEqual(new[] { locked }, leftOnDisk.ToList());
        Assert.IsTrue(File.Exists(locked));
        Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.FileName)), "the store is deleted");
    }

    // WR-01: only what was copied and verified is deleted. A file that appeared in the old folder afterwards stays and is
    // listed, whether it is under Files or a log sidecar of the store.
    [TestMethod, TestCategory("Unit")]
    public void DeleteOld_KeepsAndListsWhatAppearedAfterTheCopy()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        var target = root.Combine("new");
        Directory.CreateDirectory(target);
        var copy = DataPathMover.Copy(old, target);
        DataPathMover.Verify(old, target, copy);
        var besideACopied = Path.Combine(old, @"Files\2026\11\synced.txt");
        var inANewFolder = Path.Combine(old, @"Files\2026\12\saved.txt");
        var log = Path.Combine(old, StoreFile.LogFileName);
        Directory.CreateDirectory(Path.GetDirectoryName(inANewFolder)!);
        File.WriteAllText(besideACopied, "from a sync client");
        File.WriteAllText(inANewFolder, "from another program");
        File.WriteAllText(log, "written later");

        var leftOnDisk = DataPathMover.DeleteOld(old, target, copy);

        CollectionAssert.AreEqual(new[] { log, besideACopied, inANewFolder }, leftOnDisk.ToList());
        Assert.AreEqual("from a sync client", File.ReadAllText(besideACopied));
        Assert.AreEqual("from another program", File.ReadAllText(inANewFolder));
        Assert.IsTrue(File.Exists(log));
        Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.FileName)), "the copied store is deleted");
        Assert.IsFalse(File.Exists(Path.Combine(old, ManagedFile)), "the copied managed file is deleted");
    }

    // WR-01, 6a: when the Files tree cannot be listed, the copied files still go and the Files folder is reported.
    [TestMethod, TestCategory("Unit")]
    public void DeleteOld_WhenTheTreeCannotBeListed_ReportsTheFilesFolder()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        var target = root.Combine("new");
        Directory.CreateDirectory(target);
        var copy = DataPathMover.Copy(old, target);
        var sealedFolder = Path.Combine(old, @"Files\sealed");
        Directory.CreateDirectory(sealedFolder);

        IReadOnlyList<string> leftOnDisk;
        using (HoldExclusively.Folder(sealedFolder))
        {
            leftOnDisk = DataPathMover.DeleteOld(old, target, copy);
        }

        CollectionAssert.AreEqual(new[] { Path.Combine(old, "Files") }, leftOnDisk.ToList());
        Assert.IsFalse(File.Exists(Path.Combine(old, ManagedFile)));
        Assert.IsFalse(File.Exists(Path.Combine(old, StoreFile.FileName)));
    }

    private static IReadOnlyList<string> CopyThenDeleteOld(TempFolder root, string old)
    {
        var target = root.Combine("new");
        Directory.CreateDirectory(target);
        return DataPathMover.DeleteOld(old, target, DataPathMover.Copy(old, target));
    }

    // D-26: RemoveEmptyStore takes the store, its log and the empty Files folders, but never a file under Files.
    [TestMethod, TestCategory("Unit")]
    public void RemoveEmptyStore_RemovesTheStoreAndEmptyFolders_ButNeverAFileUnderFiles()
    {
        using var root = new TempFolder();
        var dataPath = SeedDataFolder(root.Combine("data"), withLog: true);
        Directory.CreateDirectory(Path.Combine(dataPath, "Files", "2025", "01"));
        File.WriteAllText(Path.Combine(dataPath, "notes.txt"), "kept");

        DataPathMover.RemoveEmptyStore(dataPath);

        Assert.IsFalse(File.Exists(Path.Combine(dataPath, StoreFile.FileName)));
        Assert.IsFalse(File.Exists(Path.Combine(dataPath, StoreFile.LogFileName)));
        Assert.IsTrue(File.Exists(Path.Combine(dataPath, ManagedFile)), "a file under Files is never deleted");
        Assert.IsFalse(Directory.Exists(Path.Combine(dataPath, "Files", "2025")), "an empty folder of the tree is removed");
        Assert.AreEqual("kept", File.ReadAllText(Path.Combine(dataPath, "notes.txt")));
    }

    // CR-01: a junction under Files leads to the USER's own files. The copy refuses before its first byte.
    [TestMethod, TestCategory("Unit")]
    [DataRow(@"Files\link", DisplayName = "junction directly under Files")]
    [DataRow(@"Files\2026\11\link", DisplayName = "junction deeper in the tree")]
    [DataRow("Files", DisplayName = "Files itself is a junction")]
    public void Copy_WithAJunctionAtOrUnderFiles_Refuses_AndCreatesNothing(string linkRelative)
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        var documents = SeedUserDocuments(root);
        var target = root.Combine("new");
        Directory.CreateDirectory(target);
        var documentsBefore = DirectorySnapshot.Capture(documents);
        using var link = LinkUnder(old, linkRelative, documents);

        var failure = Assert.ThrowsExactly<DataPathMoveException>(() => DataPathMover.Copy(old, target));

        Assert.AreEqual(ManagedFilesTree.LinkCause(link.Path), failure.Cause);
        Assert.AreEqual(0, failure.Partial.CreatedFiles.Count);
        Assert.AreEqual(0, Directory.GetFileSystemEntries(target).Length, "nothing was created in the target");
        documentsBefore.AssertEqual(DirectorySnapshot.Capture(documents));
    }

    // CR-01: a junction that appears after the copy stops the deletion. The refusal is not swallowed, and nothing is deleted.
    [TestMethod, TestCategory("Unit")]
    [DataRow(@"Files\link", DisplayName = "junction under Files")]
    [DataRow("Files", DisplayName = "Files itself is a junction")]
    public void DeleteOld_WithAJunctionAtOrUnderFiles_Throws_AndDeletesNothing(string linkRelative)
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        var documents = SeedUserDocuments(root);
        var documentsBefore = DirectorySnapshot.Capture(documents);
        var target = root.Combine("new");
        Directory.CreateDirectory(target);
        var copy = DataPathMover.Copy(old, target);
        using var link = LinkUnder(old, linkRelative, documents);

        var refusal = Assert.ThrowsExactly<LinkInFilesException>(() => DataPathMover.DeleteOld(old, target, copy));

        Assert.AreEqual(link.Path, refusal.LinkPath);
        Assert.IsTrue(File.Exists(Path.Combine(old, StoreFile.FileName)), "the old store stays");
        documentsBefore.AssertEqual(DirectorySnapshot.Capture(documents));
    }

    // CR-01, 3a: the removal of an empty store never enters a junction, so the empty folders of its target stay.
    [TestMethod, TestCategory("Unit")]
    [DataRow(@"Files\link", DisplayName = "junction under Files")]
    [DataRow("Files", DisplayName = "Files itself is a junction")]
    public void RemoveEmptyStore_NeverGoesThroughAJunction(string linkRelative)
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        File.Delete(Path.Combine(old, ManagedFile));
        var outside = root.Combine("outside");
        Directory.CreateDirectory(Path.Combine(outside, "empty", "deeper"));
        var outsideBefore = DirectorySnapshot.Capture(outside);
        using var link = LinkUnder(old, linkRelative, outside);

        DataPathMover.RemoveEmptyStore(old);

        Assert.IsTrue(Directory.Exists(link.Path), "the junction itself stays");
        outsideBefore.AssertEqual(DirectorySnapshot.Capture(outside));
    }

    // CR-01: a junction is never followed to decide whether there is data; it counts as data, and it refuses the change.
    [TestMethod, TestCategory("Unit")]
    public void AJunctionUnderFiles_CountsAsData_AndIsTheRefusalCause()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: false);
        File.Delete(Path.Combine(old, ManagedFile));
        Assert.IsFalse(DataPathChange.HoldsData(0, 0, old), "only empty folders");
        Assert.IsNull(DataPathChange.CheckSource(old), "ordinary folders are not links");
        var outside = root.Combine("outside");
        Directory.CreateDirectory(outside);

        using var link = LinkUnder(old, @"Files\link", outside);

        Assert.IsTrue(DataPathChange.HoldsData(0, 0, old));
        Assert.AreEqual(ManagedFilesTree.LinkCause(link.Path), DataPathChange.CheckSource(old));
    }

    private static string SeedUserDocuments(TempFolder root)
    {
        var documents = root.Combine("UserDocuments");
        Directory.CreateDirectory(Path.Combine(documents, "sub"));
        File.WriteAllText(Path.Combine(documents, "thesis.docx"), "years of work");
        File.WriteAllText(Path.Combine(documents, "sub", "photo.jpg"), "a photo");
        return documents;
    }

    // A junction at <dataPath>\<relative>, inside the temp sandbox, to a target inside the same sandbox. An existing folder at
    // that place is removed first. Disposing removes the junction itself, never its target.
    internal static TemporaryJunction LinkUnder(string dataPath, string relative, string target)
    {
        var link = Path.Combine(dataPath, relative);
        if (Directory.Exists(link))
        {
            Directory.Delete(link, recursive: true);
        }

        if (!Junction.TryCreate(link, target))
        {
            Assert.Inconclusive("The file system refused to create a junction.");
        }

        return new TemporaryJunction(link);
    }

    internal sealed record TemporaryJunction(string Path) : IDisposable
    {
        public void Dispose() => Junction.Remove(Path);
    }

    // A data folder as the application leaves it: the store with one ITEM, optionally a log sidecar, and one managed file.
    internal static string SeedDataFolder(string folder, bool withLog)
    {
        using (var store = StoreFile.OpenOrCreate(folder, mayCreateFolder: true))
        {
            store.Database!.GetCollection(StoreCollections.Items).Insert(new BsonDocument { ["_id"] = Guid.NewGuid(), ["Title"] = "Kept" });
        }

        if (withLog)
        {
            // A stray sidecar: its bytes are only copied here, never opened.
            File.WriteAllBytes(Path.Combine(folder, StoreFile.LogFileName), [1, 2, 3, 4, 5]);
        }

        var managed = Path.Combine(folder, ManagedFile);
        Directory.CreateDirectory(Path.GetDirectoryName(managed)!);
        File.WriteAllBytes(managed, [80, 75, 3, 4, 42, 42]);
        return folder;
    }
}
