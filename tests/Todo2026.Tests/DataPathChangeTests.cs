using System.IO;
using Todo2026.Core.Settings;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Change Data Path 2a (D-25, 01-SECURITY W1): an unusable target is refused with a plain cause before anything is written; a
// missing folder is created and can be taken back while empty; a folder that existed before is never deleted.
[TestClass]
public sealed class DataPathChangeTests
{
    [TestMethod, TestCategory("Unit")]
    [DataRow("", DisplayName = "empty")]
    [DataRow("   ", DisplayName = "blank")]
    [DataRow(null, DisplayName = "null")]
    public void TryPrepareTarget_RefusesABlankPath(string? input)
    {
        using var root = new TempFolder();
        var before = DirectorySnapshot.Capture(root.Path);

        Assert.IsFalse(DataPathChange.TryPrepareTarget(input, root.Path, out var target, out var cause));

        Assert.IsNull(target);
        Assert.AreEqual(DataPathChange.BlankCause, cause);
        before.AssertEqual(DirectorySnapshot.Capture(root.Path));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(@"\\.\C:\x", DisplayName = @"\\.\")]
    [DataRow(@"\\?\C:\x", DisplayName = @"\\?\")]
    [DataRow("//./C:/x", DisplayName = "//./")]
    [DataRow("//?/C:/x", DisplayName = "//?/")]
    [DataRow(@"\??\C:\x", DisplayName = @"\??\")]
    [DataRow(@"\\./C:\x", DisplayName = @"\\./ mixed separators")]
    public void TryPrepareTarget_RefusesDeviceAndNamespacePaths(string input)
    {
        using var root = new TempFolder();
        var before = DirectorySnapshot.Capture(root.Path);

        Assert.IsFalse(DataPathChange.TryPrepareTarget(input, root.Path, out var target, out var cause));

        Assert.IsNull(target);
        Assert.AreEqual(DataPathChange.DevicePathCause, cause);
        before.AssertEqual(DirectorySnapshot.Capture(root.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void TryPrepareTarget_RefusesAReservedDeviceName_WithTheValidatorCause()
    {
        using var root = new TempFolder();

        Assert.IsFalse(DataPathChange.TryPrepareTarget(Path.Combine(root.Path, "CON", "data"), root.Path, out _, out var cause));

        StringAssert.Contains(cause, "reserved");
        Assert.IsFalse(Directory.Exists(Path.Combine(root.Path, "CON")));
    }

    [TestMethod, TestCategory("Unit")]
    public void TryPrepareTarget_RefusesAPathUnderAFile_AsCannotBeCreated_AndCreatesNothing()
    {
        using var root = new TempFolder();
        var file = root.Combine("notes.txt");
        File.WriteAllText(file, "a file");
        var before = DirectorySnapshot.Capture(root.Path);

        Assert.IsFalse(DataPathChange.TryPrepareTarget(Path.Combine(file, "Data"), root.Path, out var target, out var cause));

        Assert.IsNull(target);
        Assert.AreEqual(DataPathChange.CannotCreateCause, cause);
        before.AssertEqual(DirectorySnapshot.Capture(root.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void TryPrepareTarget_RefusesAFile_AsNotAFolder()
    {
        using var root = new TempFolder();
        var file = root.Combine("notes.txt");
        File.WriteAllText(file, "a file");

        Assert.IsFalse(DataPathChange.TryPrepareTarget(file, root.Path, out _, out var cause));

        Assert.AreEqual(DataPathChange.NotAFolderCause, cause);
    }

    [TestMethod, TestCategory("Unit")]
    public void TryPrepareTarget_CreatesAMissingNestedFolder_AndRemoveCreatedFolder_TakesItAllBack()
    {
        using var root = new TempFolder();
        var input = root.Combine("a", "b", "c");

        Assert.IsTrue(DataPathChange.TryPrepareTarget(input, root.Path, out var target, out var cause), cause);

        Assert.AreEqual(input, target.FullPath);
        Assert.IsTrue(target.CreatedFolder);
        Assert.AreEqual(root.Combine("a"), target.CreatedRoot);
        Assert.IsTrue(Directory.Exists(input));
        Assert.AreEqual(0, Directory.EnumerateFileSystemEntries(input).Count(), "the write probe is gone");

        DataPathChange.RemoveCreatedFolder(target);

        Assert.IsFalse(Directory.Exists(root.Combine("a")), "every folder the check created is removed while empty");
        Assert.IsTrue(Directory.Exists(root.Path));
    }

    [TestMethod, TestCategory("Unit")]
    public void RemoveCreatedFolder_LeavesACreatedFolderThatIsNoLongerEmpty()
    {
        using var root = new TempFolder();
        Assert.IsTrue(DataPathChange.TryPrepareTarget(root.Combine("new"), root.Path, out var target, out _));
        File.WriteAllText(Path.Combine(target.FullPath, "kept.txt"), "kept");

        DataPathChange.RemoveCreatedFolder(target);

        Assert.IsTrue(File.Exists(Path.Combine(target.FullPath, "kept.txt")));
    }

    [TestMethod, TestCategory("Unit")]
    public void AnExistingFolder_IsAccepted_NotMarkedCreated_AndNeverDeleted()
    {
        using var root = new TempFolder();
        var existing = root.Combine("existing");
        Directory.CreateDirectory(existing);

        Assert.IsTrue(DataPathChange.TryPrepareTarget(existing + Path.DirectorySeparatorChar, root.Path, out var target, out _));

        Assert.AreEqual(existing, target.FullPath, "trailing separators are trimmed");
        Assert.IsFalse(target.CreatedFolder);
        Assert.IsNull(target.CreatedRoot);
        DataPathChange.RemoveCreatedFolder(target);
        Assert.IsTrue(Directory.Exists(existing));
    }

    [TestMethod, TestCategory("Unit")]
    public void ARelativePath_ResolvesAgainstTheBaseDirectory()
    {
        using var baseDirectory = new TempFolder();

        Assert.IsTrue(DataPathChange.TryPrepareTarget("Other", baseDirectory.Path, out var target, out _));

        Assert.AreEqual(baseDirectory.Combine("Other"), target.FullPath);
        Assert.IsTrue(Directory.Exists(target.FullPath));
    }

    // D-25 2b: the same folder (letter case and trailing separators ignored) and any folder inside it are refused, in both
    // states; a parent and a sibling that shares a name prefix are accepted.
    [TestMethod, TestCategory("Unit")]
    [DataRow(@"C:\D\Data", @"c:\d\data\", true, DataPathChange.SameFolderCause, DisplayName = "same, case and trailing separator")]
    [DataRow(@"C:\D\Data", @"C:\D\Data", false, DataPathChange.SameFolderCause, DisplayName = "same, unavailable")]
    [DataRow(@"C:\D\Data", @"C:\D\Data\Sub", true, DataPathChange.InsideCause, DisplayName = "inside")]
    [DataRow(@"C:\D\Data\", @"C:\D\DATA\Sub\Deeper", false, DataPathChange.InsideCause, DisplayName = "inside, unavailable")]
    [DataRow(@"C:\D\Data", @"C:\D", true, null, DisplayName = "parent")]
    [DataRow(@"C:\D\Data", @"C:\D\Database", true, null, DisplayName = "sibling sharing a prefix")]
    public void CheckTarget_RefusesTheSameFolderAndFoldersInsideIt(string current, string target, bool available, string? expected)
    {
        Assert.AreEqual(expected, DataPathChange.CheckTarget(current, target, available));
    }

    // D-25 2c, Pitfall 19: with an available Data Path, a target holding the store, its log sidecar or a Files folder is refused;
    // with an unavailable one (3b) it is accepted. Unrelated files do not count.
    [TestMethod, TestCategory("Unit")]
    [DataRow("Todo2026.db", false, DisplayName = "store")]
    [DataRow("Todo2026-log.db", false, DisplayName = "log sidecar")]
    [DataRow("Files", true, DisplayName = "Files folder")]
    public void CheckTarget_RefusesATargetWithDataOfTodo2026_OnlyWhileTheCurrentDataPathIsAvailable(string name, bool isFolder)
    {
        using var root = new TempFolder();
        var current = root.Combine("current");
        var target = root.Combine("target");
        Directory.CreateDirectory(target);
        if (isFolder)
        {
            Directory.CreateDirectory(Path.Combine(target, name));
        }
        else
        {
            File.WriteAllText(Path.Combine(target, name), "x");
        }

        Assert.AreEqual(DataPathChange.HoldsDataCause, DataPathChange.CheckTarget(current, target, currentAvailable: true));
        Assert.IsNull(DataPathChange.CheckTarget(current, target, currentAvailable: false));
    }

    [TestMethod, TestCategory("Unit")]
    public void CheckTarget_AcceptsATargetWithOnlyUnrelatedFiles()
    {
        using var root = new TempFolder();
        var target = root.Combine("target");
        Directory.CreateDirectory(target);
        File.WriteAllText(Path.Combine(target, "notes.txt"), "x");
        Directory.CreateDirectory(Path.Combine(target, "Photos"));

        Assert.IsNull(DataPathChange.CheckTarget(root.Combine("current"), target, currentAvailable: true));
    }

    // D-26 (3a): no ITEM, no TAG and no file under Files is "no data"; a missing Files folder holds no file.
    [TestMethod, TestCategory("Unit")]
    public void HoldsData_IsFalse_WithNoItemNoTag_AndNoFilesFolder()
    {
        using var root = new TempFolder();
        var dataPath = root.Combine("data");
        Directory.CreateDirectory(dataPath);
        File.WriteAllText(Path.Combine(dataPath, "notes.txt"), "not data of the application");

        Assert.IsFalse(DataPathChange.HoldsData(0, 0, dataPath));
    }

    // D-26: empty folders under Files do not count.
    [TestMethod, TestCategory("Unit")]
    public void HoldsData_IsFalse_WithAnEmptyFilesTree()
    {
        using var root = new TempFolder();
        var dataPath = root.Combine("data");
        Directory.CreateDirectory(Path.Combine(dataPath, "Files", "2026", "11"));

        Assert.IsFalse(DataPathChange.HoldsData(0, 0, dataPath));
    }

    [TestMethod, TestCategory("Unit")]
    public void HoldsData_IsTrue_WithOneFileAnywhereUnderFiles()
    {
        using var root = new TempFolder();
        var dataPath = root.Combine("data");
        var folder = Path.Combine(dataPath, "Files", "2026", "11");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "a.txt"), "x");

        Assert.IsTrue(DataPathChange.HoldsData(0, 0, dataPath));
    }

    // One ITEM of any Status (an ARCHIVED one too), or one TAG that no ITEM carries, is data.
    [TestMethod, TestCategory("Unit")]
    [DataRow(1, 0, DisplayName = "one ITEM")]
    [DataRow(0, 1, DisplayName = "one TAG")]
    public void HoldsData_IsTrue_WithOneItemOrOneTag(int itemCount, int tagCount)
    {
        using var root = new TempFolder();
        var dataPath = root.Combine("data");
        Directory.CreateDirectory(dataPath);

        Assert.IsTrue(DataPathChange.HoldsData(itemCount, tagCount, dataPath));
    }
}
