using System.IO;
using Todo2026.App.Services.Links;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;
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

    // Code review IN-05: a managed target that names an existing folder (Files\2026) is a folder, not a managed file; a file, a
    // missing target and text outside Files\ are not folders.
    [TestMethod, TestCategory("Unit")]
    public void IsFolder_IsTrueOnlyForAnExistingFolderInsideFiles()
    {
        using var folder = new TempFolder();
        Write(folder, MailFile);
        var store = new ManagedFileStore(folder.Path);

        Assert.IsTrue(store.IsFolder(@"Files\2026"));
        Assert.IsTrue(store.IsFolder("files/2026/11/"));
        Assert.IsFalse(store.IsFolder(MailFile));
        Assert.IsFalse(store.IsFolder(@"Files\2025"));
        Assert.IsFalse(store.IsFolder(@"..\x"));
        Assert.IsFalse(store.IsFolder("Files"));
        Assert.IsFalse(store.IsFolder(""));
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

    // Save ITEM 3a, concurrency edge: a file held open by another program (Word holds its document with a sharing violation,
    // 0x80070020) is left on disk and reported with the plain cause; the method does not throw.
    [TestMethod, TestCategory("Unit")]
    public void DeleteFiles_AFileHeldOpenByAnotherProgram_IsLeftOnDiskAndReported()
    {
        using var folder = new TempFolder();
        var file = Write(folder, MailFile);
        var store = new ManagedFileStore(folder.Path);

        IReadOnlyList<FileLeftOnDisk> leftovers;
        using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            leftovers = store.DeleteFiles([MailFile]);
        }

        Assert.AreEqual(1, leftovers.Count);
        Assert.AreEqual(new FileLeftOnDisk("a.eml", ManagedFileStore.FileInUse), leftovers[0]);
        Assert.IsTrue(File.Exists(file));
    }

    // Save ITEM 3a, T-5-26: a read-only file is reported and never changed: the attribute is still set afterwards.
    [TestMethod, TestCategory("Unit")]
    public void DeleteFiles_AReadOnlyFile_IsLeftOnDiskAndReported_AndItsAttributesAreUnchanged()
    {
        using var folder = new TempFolder();
        var file = Write(folder, MailFile);
        new FileInfo(file).IsReadOnly = true; // test code may change attributes; the app never does
        var attributesBefore = File.GetAttributes(file);
        var store = new ManagedFileStore(folder.Path);

        var leftovers = store.DeleteFiles([MailFile]);

        Assert.AreEqual(1, leftovers.Count);
        Assert.AreEqual(new FileLeftOnDisk("a.eml", ManagedFileStore.FileReadOnly), leftovers[0]);
        Assert.IsTrue(File.Exists(file));
        Assert.IsTrue(new FileInfo(file).IsReadOnly, "still read-only");
        Assert.AreEqual(attributesBefore, File.GetAttributes(file), "the attributes are unchanged");
    }

    // Idempotency edge: a file that is already gone, or whose month folder (or the whole Files folder) is gone, is no problem.
    [TestMethod, TestCategory("Unit")]
    [DataRow(@"Files\2026\11\gone.eml", DisplayName = "the file is gone")]
    [DataRow(@"Files\2026\12\a.eml", DisplayName = "the month folder is gone")]
    [DataRow(@"Files\2031\01\a.eml", DisplayName = "the year folder is gone")]
    public void DeleteFiles_AMissingFileOrFolder_IsIgnored(string target)
    {
        using var folder = new TempFolder();
        Write(folder, MailFile);
        var store = new ManagedFileStore(folder.Path);

        Assert.AreEqual(0, store.DeleteFiles([target]).Count);
        Assert.AreEqual(0, store.DeleteFiles([target]).Count, "a second time too");
    }

    [TestMethod, TestCategory("Unit")]
    public void DeleteFiles_WhenTheFilesFolderDoesNotExist_ReportsNothing()
    {
        using var folder = new TempFolder();
        var store = new ManagedFileStore(folder.Path);

        Assert.AreEqual(0, store.DeleteFiles([MailFile]).Count);
    }

    // T-5-24: text that does not resolve inside Files\ (traversal, rooted, the Files folder, an alternate data stream) is never
    // deleted, even when a file exists there, and is reported.
    [TestMethod, TestCategory("Unit")]
    [DataRow(@"Files\..\outside.txt")]
    [DataRow(@"..\outside.txt")]
    [DataRow("Files")]
    [DataRow(@"Files\2026\11\a.eml::$DATA")]
    public void DeleteFiles_TextOutsideTheManagedFolder_IsNeverDeleted_AndIsReported(string target)
    {
        using var folder = new TempFolder();
        var inside = Write(folder, MailFile);
        var outside = Write(folder, "outside.txt");
        var store = new ManagedFileStore(folder.Path);

        var leftovers = store.DeleteFiles([target]);

        Assert.AreEqual(1, leftovers.Count);
        Assert.AreEqual(ManagedFileStore.OutsideFilesFolder, leftovers[0].Cause);
        Assert.IsTrue(File.Exists(inside));
        Assert.IsTrue(File.Exists(outside));
    }

    [TestMethod, TestCategory("Unit")]
    public void DeleteFiles_ARootedPath_IsNeverDeleted_AndIsReported()
    {
        using var folder = new TempFolder();
        var file = Write(folder, MailFile);
        var store = new ManagedFileStore(folder.Path);

        var leftovers = store.DeleteFiles([file]);

        Assert.AreEqual(new FileLeftOnDisk("a.eml", ManagedFileStore.OutsideFilesFolder), leftovers.Single());
        Assert.IsTrue(File.Exists(file), "a LINK to the USER's own file (an absolute path) never causes a deletion");
    }

    // T-5-24: with Files\2026\junc a junction to a folder outside the Data Path, Files\2026\junc\a.eml passes the text test but
    // its final path lies outside Files\: the file is never deleted and is reported.
    [TestMethod, TestCategory("Unit")]
    public void DeleteFiles_AFileReachedThroughAJunctionOutsideFiles_IsNeverDeleted_AndIsReported()
    {
        using var folder = new TempFolder();
        using var outside = new TempFolder();
        var victim = outside.Combine("a.eml");
        File.WriteAllText(victim, "the USER's own file");
        Directory.CreateDirectory(folder.Combine("Files", "2026"));
        var junction = folder.Combine("Files", "2026", "junc");
        if (!Junction.TryCreate(junction, outside.Path))
        {
            Assert.Inconclusive("A directory junction could not be created in the temp folder.");
        }

        try
        {
            Assert.IsTrue(File.Exists(folder.Combine("Files", "2026", "junc", "a.eml")), "the junction leads to the outside file");
            var store = new ManagedFileStore(folder.Path);

            var leftovers = store.DeleteFiles([@"Files\2026\junc\a.eml"]);

            Assert.AreEqual(new FileLeftOnDisk("a.eml", ManagedFileStore.OutsideFilesFolder), leftovers.Single());
            Assert.IsTrue(File.Exists(victim), "the outside file is untouched");
        }
        finally
        {
            Junction.Remove(junction);
        }
    }

    // D-30, Phase 5 review IN-01 (05-SECURITY R-1): with Files\2026\via a junction to Files\2026\real (both inside Files\), the
    // file reached through the junction is deleted at its real location and nothing is reported.
    [TestMethod, TestCategory("Unit")]
    public void DeleteFiles_AFileReachedThroughAJunctionInsideFiles_IsDeletedAtItsRealLocation()
    {
        using var folder = new TempFolder();
        var real = Write(folder, @"Files\2026\real\b.txt");
        var junction = folder.Combine("Files", "2026", "via");
        if (!Junction.TryCreate(junction, Path.GetDirectoryName(real)!))
        {
            Assert.Inconclusive("A directory junction could not be created in the temp folder.");
        }

        try
        {
            var store = new ManagedFileStore(folder.Path);

            var leftovers = store.DeleteFiles([@"Files\2026\via\b.txt"]);

            Assert.AreEqual(0, leftovers.Count);
            Assert.IsFalse(File.Exists(real), "the real file is deleted");
        }
        finally
        {
            Junction.Remove(junction);
        }
    }

    // Ordering edge: the files are handled in the given order; one that cannot be deleted does not stop the others.
    [TestMethod, TestCategory("Unit")]
    public void DeleteFiles_OneFailure_DoesNotStopTheOthers_AndLeftoversKeepTheGivenOrder()
    {
        using var folder = new TempFolder();
        var first = Write(folder, @"Files\2026\11\first.eml");
        var locked = Write(folder, @"Files\2026\11\locked.eml");
        var readOnly = Write(folder, @"Files\2026\11\readonly.eml");
        var last = Write(folder, @"Files\2026\11\last.eml");
        new FileInfo(readOnly).IsReadOnly = true;
        var store = new ManagedFileStore(folder.Path);

        IReadOnlyList<FileLeftOnDisk> leftovers;
        using (new FileStream(locked, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            leftovers = store.DeleteFiles(
                [@"Files\2026\11\first.eml", @"Files\2026\11\locked.eml", @"Files\2026\11\readonly.eml", @"Files\2026\11\last.eml"]);
        }

        CollectionAssert.AreEqual(
            new[]
            {
                new FileLeftOnDisk("locked.eml", ManagedFileStore.FileInUse),
                new FileLeftOnDisk("readonly.eml", ManagedFileStore.FileReadOnly),
            },
            leftovers.ToArray());
        Assert.IsFalse(File.Exists(first));
        Assert.IsFalse(File.Exists(last));
        Assert.IsTrue(File.Exists(locked));
        Assert.IsTrue(File.Exists(readOnly));
    }

    // ----- CreateUnique (Create FILE and add LINK 5, 5a; D-12, research Pattern 8) -----

    private static readonly DateTime Moment = new(2026, 11, 26, 14, 15, 0);
    private static readonly byte[] Content = [1, 2, 3];
    private const string Month = @"Files\2026\11\";
    private static readonly string[] JustTheNote = ["note-20261126-141500-meeting-notes.docx"];
    private static readonly string[] JustTheBlockingFile = ["Files"];

    private static void WriteContent(Stream stream) => stream.Write(Content);

    // Every file in the managed folder of the moment (Files\2026\11), by name; none when the folder does not exist.
    private static string[] FilesOfTheMonth(TempFolder folder)
    {
        var month = folder.Combine("Files", "2026", "11");
        return Directory.Exists(month) ? [.. Directory.GetFiles(month).Select(Path.GetFileName).OfType<string>().Order()] : [];
    }

    // The content goes into Files\<YYYY>\<MM>\note-<yyyyMMdd-HHmmss>-<slug>.docx; the relative target is returned and no .tmp is left.
    [TestMethod, TestCategory("Unit")]
    public void CreateUnique_WritesTheContent_UnderTheNameOfTheMoment_AndLeavesNoTmp()
    {
        using var folder = new TempFolder();
        var store = new ManagedFileStore(folder.Path);

        var relative = store.CreateUnique(ManagedFileKind.Note, "Meeting notes", Moment, WriteContent);

        Assert.AreEqual(Month + "note-20261126-141500-meeting-notes.docx", relative);
        CollectionAssert.AreEqual(Content, File.ReadAllBytes(store.Resolve(relative)!));
        CollectionAssert.AreEqual(JustTheNote, FilesOfTheMonth(folder));
    }

    // ITEM-14 idempotency edge: the same caption in the same second gives a second file with -2, then -3; nothing is overwritten.
    [TestMethod, TestCategory("Unit")]
    public void CreateUnique_TwiceInTheSameSecond_GivesTheSecondFile_TheSuffix2()
    {
        using var folder = new TempFolder();
        var store = new ManagedFileStore(folder.Path);

        var first = store.CreateUnique(ManagedFileKind.Note, "Meeting notes", Moment, WriteContent);
        var second = store.CreateUnique(ManagedFileKind.Note, "Meeting notes", Moment, stream => stream.Write([9]));
        var third = store.CreateUnique(ManagedFileKind.Note, "Meeting notes", Moment, WriteContent);

        Assert.AreEqual(Month + "note-20261126-141500-meeting-notes.docx", first);
        Assert.AreEqual(Month + "note-20261126-141500-meeting-notes-2.docx", second);
        Assert.AreEqual(Month + "note-20261126-141500-meeting-notes-3.docx", third);
        CollectionAssert.AreEqual(Content, File.ReadAllBytes(store.Resolve(first)!), "the first file is not overwritten");
        CollectionAssert.AreEqual(new byte[] { 9 }, File.ReadAllBytes(store.Resolve(second)!));
        Assert.AreEqual(3, FilesOfTheMonth(folder).Length, "no .tmp is left");
    }

    // A .tmp of the same name that another creation holds is not ours: it is left alone and the next name is used.
    [TestMethod, TestCategory("Unit")]
    public void CreateUnique_ATmpOfTheSameNameThatIsNotOurs_IsLeftAlone_AndTheNextNameIsUsed()
    {
        using var folder = new TempFolder();
        var store = new ManagedFileStore(folder.Path);
        var foreignTmp = Write(folder, Month + "note-20261126-141500-meeting-notes.docx.tmp");

        var relative = store.CreateUnique(ManagedFileKind.Note, "Meeting notes", Moment, WriteContent);

        Assert.AreEqual(Month + "note-20261126-141500-meeting-notes-2.docx", relative);
        Assert.AreEqual("managed", File.ReadAllText(foreignTmp));
    }

    // T-5-33: a writer that fails leaves nothing behind (its .tmp is removed) and the failure is an IOException with the plain cause.
    [TestMethod, TestCategory("Unit")]
    public void CreateUnique_AWriterThatThrows_LeavesNothingBehind_AndThrowsThePlainCause()
    {
        using var folder = new TempFolder();
        var store = new ManagedFileStore(folder.Path);
        var failure = new InvalidOperationException("The writer failed.");

        var thrown = Assert.ThrowsExactly<IOException>(() => store.CreateUnique(
            ManagedFileKind.Note,
            "Meeting notes",
            Moment,
            stream =>
            {
                stream.Write(Content);
                throw failure;
            }));

        Assert.AreEqual("The system reported: The writer failed.", thrown.Message);
        Assert.AreSame(failure, thrown.InnerException);
        Assert.AreEqual(0, FilesOfTheMonth(folder).Length, "no file and no .tmp");
    }

    // 5a: a Data Path whose Files folder cannot be created (a file named Files is in the way) creates nothing; the cause is plain.
    [TestMethod, TestCategory("Unit")]
    public void CreateUnique_WhenTheFilesFolderIsBlocked_CreatesNothing_AndThrowsThePlainCause()
    {
        using var folder = new TempFolder();
        File.WriteAllText(folder.Combine("Files"), "not a folder");
        var store = new ManagedFileStore(folder.Path);

        var thrown = Assert.ThrowsExactly<IOException>(
            () => store.CreateUnique(ManagedFileKind.Note, "Meeting notes", Moment, WriteContent));

        Assert.AreEqual(StoreFailure.CannotCreate, thrown.Message);
        Assert.IsTrue(File.Exists(folder.Combine("Files")), "the blocking file is untouched");
        CollectionAssert.AreEqual(
            JustTheBlockingFile,
            Directory.GetFileSystemEntries(folder.Path).Select(Path.GetFileName).ToArray(),
            "nothing else is created");
    }
}
