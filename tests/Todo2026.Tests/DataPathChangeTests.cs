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
}
