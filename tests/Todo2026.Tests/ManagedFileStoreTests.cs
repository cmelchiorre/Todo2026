using System.IO;
using Todo2026.App.Services.Links;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// ManagedFileStore (D-13, D-26, T-5-24): resolves a relative managed target only inside <DataPath>\Files\ and deletes the files
// Save leaves staged, best effort, on real files in a temp Data Path. A file it cannot delete is reported, never forced.
[TestClass]
public sealed class ManagedFileStoreTests
{
    private const string MailFile = @"Files\2026\11\a.eml";

    private static string Write(TempFolder folder, string relative)
    {
        var file = Path.Combine(folder.Path, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "managed");
        return file;
    }

    // Resolve gives the full path of a managed target under the Data Path, and null for text that is not a managed file.
    [TestMethod, TestCategory("Unit")]
    public void Resolve_GivesTheFullPathInsideFiles_AndNullForAnythingElse()
    {
        using var folder = new TempFolder();
        var store = new ManagedFileStore(folder.Path);

        Assert.AreEqual(folder.Combine("Files", "2026", "11", "a.eml"), store.Resolve(MailFile));
        Assert.IsNull(store.Resolve(@"..\x"));
        Assert.IsNull(store.Resolve(@"C:\Windows\win.ini"));
        Assert.IsNull(store.Resolve("Files"));
        Assert.IsNull(store.Resolve(""));
    }

    // Tracer: DeleteFiles deletes an existing managed file and reports nothing.
    [TestMethod, TestCategory("Unit")]
    public void DeleteFiles_DeletesAnExistingManagedFile_AndReportsNothing()
    {
        using var folder = new TempFolder();
        var file = Write(folder, MailFile);
        var store = new ManagedFileStore(folder.Path);

        var leftovers = store.DeleteFiles([MailFile]);

        Assert.AreEqual(0, leftovers.Count);
        Assert.IsFalse(File.Exists(file), "the file is deleted");
        Assert.IsTrue(Directory.Exists(Path.GetDirectoryName(file)), "its folder stays");
    }
}
