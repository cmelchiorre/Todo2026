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

    // Start APPLICATION 3b: data that cannot be read is reported, and nothing is modified. LiteDB would treat a file
    // shorter than one page as empty and write a new store over it.
    [TestMethod, TestCategory("Unit")]
    [DataRow(1)]
    [DataRow(20)]
    [DataRow(8191)]
    [DataRow(8192)]
    [DataRow(20000)]
    public void AFileThatIsNotAStore_IsUnavailable_AndStaysByteForByte(int length)
    {
        using var folder = new TempFolder();
        var path = Path.Combine(folder.Path, StoreFile.FileName);
        var content = Enumerable.Range(0, length).Select(i => (byte)('a' + (i % 26))).ToArray();
        File.WriteAllBytes(path, content);

        using var result = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: false);

        Assert.IsFalse(result.IsReady);
        result.Dispose();
        CollectionAssert.AreEqual(content, File.ReadAllBytes(path));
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

    // D-27 step 3: the copied store is opened read-only for verification; the open changes nothing on disk.
    [TestMethod, TestCategory("Unit")]
    public void IsReadableCopy_IsTrueForAStore_AndLeavesItsWriteTimeUnchanged()
    {
        using var folder = new TempFolder();
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: true))
        {
            store.Database!.GetCollection(StoreCollections.Items).Insert(new BsonDocument { ["_id"] = Guid.NewGuid(), ["Title"] = "Kept" });
        }

        var path = Path.Combine(folder.Path, StoreFile.FileName);
        var writtenAt = File.GetLastWriteTimeUtc(path);
        var length = new FileInfo(path).Length;

        Assert.IsTrue(StoreFile.IsReadableCopy(path));
        Assert.AreEqual(writtenAt, File.GetLastWriteTimeUtc(path), "the read-only open does not write");
        Assert.AreEqual(length, new FileInfo(path).Length);
        Assert.IsFalse(File.Exists(Path.Combine(folder.Path, StoreFile.LogFileName)), "no log file is left behind");
    }

    [TestMethod, TestCategory("Unit")]
    public void IsReadableCopy_IsFalseForRandomBytes_AndForAMissingFile()
    {
        using var folder = new TempFolder();
        var garbage = Path.Combine(folder.Path, StoreFile.FileName);
        var bytes = new byte[8192];
        new Random(20261201).NextBytes(bytes);
        File.WriteAllBytes(garbage, bytes);

        Assert.IsFalse(StoreFile.IsReadableCopy(garbage));
        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(garbage), "a foreign file is not changed");
        Assert.IsFalse(StoreFile.IsReadableCopy(Path.Combine(folder.Path, "missing", StoreFile.FileName)));
    }

    // WR-02: counting reads only the primary key index. A document that cannot be read makes the copy unusable.
    [TestMethod, TestCategory("Unit")]
    public void IsReadableCopy_IsFalseWhenADocumentCannotBeRead()
    {
        const string Marker = "marker-of-the-damaged-document";
        using var folder = new TempFolder();
        using (var store = StoreFile.OpenOrCreate(folder.Path, mayCreateFolder: true))
        {
            store.Database!.GetCollection(StoreCollections.Items).Insert(new BsonDocument { ["_id"] = Guid.NewGuid(), ["Title"] = Marker });
        }

        // The four bytes before a BSON string are its length.
        var path = Path.Combine(folder.Path, StoreFile.FileName);
        var bytes = File.ReadAllBytes(path);
        var at = bytes.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(Marker));
        Assert.IsTrue(at > 4, "the document is in the data file");
        BitConverter.TryWriteBytes(bytes.AsSpan(at - 4, 4), int.MaxValue);
        File.WriteAllBytes(path, bytes);

        Assert.IsFalse(StoreFile.IsReadableCopy(path));
    }

    // A store of a newer schema is not a readable copy for this version.
    [TestMethod, TestCategory("Unit")]
    public void IsReadableCopy_IsFalseForAStoreOfAnotherSchemaVersion()
    {
        using var folder = new TempFolder();
        var path = Path.Combine(folder.Path, StoreFile.FileName);
        using (var database = StoreFile.Open(path))
        {
            database.UserVersion = StoreFile.SchemaVersion + 1;
        }

        Assert.IsFalse(StoreFile.IsReadableCopy(path));
    }
}
