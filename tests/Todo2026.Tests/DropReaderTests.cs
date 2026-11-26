using System.IO;
using System.Windows;
using Todo2026.App.Services.Drops;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// Reading a drop on the Links control (Add LINK to ITEM (Drag and Drop); ITEM-12, INTEG-02, D-09, D-18). Drops are real WPF
// DataObjects built in memory: no clipboard, no OLE drag, no network.
[TestClass]
public sealed class DropReaderTests
{
    internal static DataObject FileDrop(params string[] paths)
    {
        var data = new DataObject();
        data.SetData(DataFormats.FileDrop, paths);
        return data;
    }

    // INTEG-02 tracer: the standard Windows file drop is a string[] of full paths; one existing file is a LocalItem with the path
    // normalised by Path.GetFullPath (spaces and non-ASCII characters kept verbatim) and IsFolder false.
    [TestMethod, TestCategory("Unit")]
    public void OneFile_IsALocalItem_WithTheNormalisedFullPath()
    {
        using var temp = new TempFolder();
        Directory.CreateDirectory(temp.Combine("x y"));
        var file = temp.Combine("x y", "Rechnung März.pdf");
        File.WriteAllBytes(file, [1, 2, 3]);
        var written = file.Replace('\\', '/');

        var result = DropReader.Read(FileDrop(written));

        Assert.AreEqual(new DropResult.LocalItem(Path.GetFullPath(written), false), result);
        Assert.AreEqual(DropCheck.Acceptable, DropReader.Inspect(FileDrop(written)));
    }
}
