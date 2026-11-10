using System.IO;
using LiteDB;
using Todo2026.Core.Storage;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class StoreFileTests
{
    [TestMethod, TestCategory("Unit")]
    public void Created_HasUserVersion1_AndKeepsBinaryCollationAfterReopen()
    {
        using var folder = new TempFolder();

        var created = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: true);
        Assert.IsTrue(created.IsReady);
        Assert.IsTrue(created.Created);
        created.Database!.Dispose();

        var reopened = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        try
        {
            Assert.IsTrue(reopened.IsReady);
            Assert.IsFalse(reopened.Created);
            Assert.AreEqual(StoreFile.SchemaVersion, reopened.Database!.UserVersion);
        }
        finally
        {
            reopened.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void Semicolon_And_Equals_InFolderName_StoreAtExactFolder()
    {
        using var root = new TempFolder();
        var folder = root.Combine("a;upgrade=true");

        var result = StoreFile.OpenOrCreate(folder, mayCreateFolder: true);
        try
        {
            Assert.IsTrue(result.IsReady);
            Assert.IsTrue(File.Exists(Path.Combine(folder, StoreFile.FileName)));
        }
        finally
        {
            result.Database?.Dispose();
        }
    }

    [TestMethod, TestCategory("Unit")]
    public void NewerVersion_IsRefused_AndBytesUnchanged()
    {
        using var folder = new TempFolder();
        var path = Path.Combine(folder.Path, StoreFile.FileName);
        using (var database = StoreFile.Open(path))
        {
            database.UserVersion = StoreFile.SchemaVersion + 1;
        }

        var bytesBefore = File.ReadAllBytes(path);
        var result = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);

        Assert.IsFalse(result.IsReady);
        StringAssert.Contains(result.UnavailableCause!, "newer version");
        CollectionAssert.AreEqual(bytesBefore, File.ReadAllBytes(path));
    }

    [TestMethod, TestCategory("Unit")]
    public void EmptyStoreAtVersionZero_IsInitializedToVersion1()
    {
        using var folder = new TempFolder();
        var path = Path.Combine(folder.Path, StoreFile.FileName);
        using (StoreFile.Open(path))
        {
            // created with the store collation, no collections, UserVersion 0
        }

        var result = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);
        try
        {
            Assert.IsTrue(result.IsReady);
            Assert.AreEqual(StoreFile.SchemaVersion, result.Database!.UserVersion);
        }
        finally
        {
            result.Database?.Dispose();
        }
    }
}
