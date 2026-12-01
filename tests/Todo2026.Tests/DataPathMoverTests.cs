using System.IO;
using LiteDB;
using Todo2026.App.Services;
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

    [TestMethod, TestCategory("Unit")]
    public void DeleteOld_RemovesTheStore_TheLog_AndTheFilesTree_AndLeavesOtherFiles()
    {
        using var root = new TempFolder();
        var old = SeedDataFolder(root.Combine("old"), withLog: true);
        var readme = Path.Combine(old, "readme.txt");
        File.WriteAllText(readme, "kept");

        var leftOnDisk = DataPathMover.DeleteOld(old);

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

        DataPathMover.Rollback(failure.Partial);

        before.AssertEqual(DirectorySnapshot.Capture(target));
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
