using System.IO;
using System.Text;
using Todo2026.Core.Settings;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

[TestClass]
public sealed class SettingsFileTests
{
    [TestMethod, TestCategory("Unit")]
    public void Load_ValidAbsoluteDataPath_ReturnsValid()
    {
        using var folder = new TempFolder();
        var path = folder.Combine("settings.yaml");
        File.WriteAllText(path, "dataPath: D:\\Todo\n", new UTF8Encoding(false));

        var result = SettingsFile.Load(path);

        Assert.AreEqual(SettingsLoadStatus.Valid, result.Status);
        Assert.AreEqual("D:\\Todo", result.StoredDataPath);
    }

    [TestMethod, TestCategory("Unit")]
    public void Load_UnknownKey_IsInvalid()
    {
        using var folder = new TempFolder();
        var path = folder.Combine("settings.yaml");
        File.WriteAllText(path, "dataPath: Data\nlanguage: en\n", new UTF8Encoding(false));

        var result = SettingsFile.Load(path);

        Assert.AreEqual(SettingsLoadStatus.Invalid, result.Status);
    }

    [TestMethod, TestCategory("Unit")]
    public void Load_DataPathFailingValidator_IsInvalidWithReason()
    {
        using var folder = new TempFolder();
        var path = folder.Combine("settings.yaml");
        File.WriteAllText(path, "dataPath: D:\\NUL\\Todo\n", new UTF8Encoding(false));

        var result = SettingsFile.Load(path);

        Assert.AreEqual(SettingsLoadStatus.Invalid, result.Status);
        StringAssert.Contains(result.Problem!, "reserved");
    }

    [TestMethod, TestCategory("Unit")]
    public void Load_Missing_ReturnsMissing()
    {
        using var folder = new TempFolder();

        Assert.AreEqual(SettingsLoadStatus.Missing, SettingsFile.Load(folder.Combine("settings.yaml")).Status);
    }

    [TestMethod, TestCategory("Unit")]
    public void Load_FileJustOver64Kb_IsInvalidWithoutReading()
    {
        using var folder = new TempFolder();
        var path = folder.Combine("settings.yaml");
        File.WriteAllBytes(path, new byte[SettingsFile.MaxSizeBytes + 1]);

        var result = SettingsFile.Load(path);

        Assert.AreEqual(SettingsLoadStatus.Invalid, result.Status);
        StringAssert.Contains(result.Problem!, "64 KB");
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow("", "empty", DisplayName = "empty file")]
    [DataRow("  \n\t ", "empty", DisplayName = "whitespace only")]
    [DataRow("dataPath:\n", "missing or empty", DisplayName = "dataPath without value")]
    [DataRow("dataPath: Data\nlanguage: en\n", "understands", DisplayName = "unknown key")]
    [DataRow("dataPath: \"bad\\x01name\"\n", "characters", DisplayName = "character Windows forbids")]
    [DataRow("dataPath: '\\\\.\\C:\\x'\n", "device", DisplayName = "device path")]
    [DataRow("dataPath: 'C:\\CON\\data'\n", "reserved", DisplayName = "reserved device name")]
    [DataRow("dataPath: '\\foo'\n", "not fully qualified", DisplayName = "rooted but not fully qualified")]
    public void Load_InvalidVariant_IsInvalid_WithAPlainProblem(string content, string problemFragment)
    {
        using var folder = new TempFolder();
        var path = folder.Combine("settings.yaml");
        File.WriteAllText(path, content, new UTF8Encoding(false));

        var result = SettingsFile.Load(path);

        Assert.AreEqual(SettingsLoadStatus.Invalid, result.Status);
        StringAssert.Contains(result.Problem!, problemFragment);
        Assert.IsFalse(result.Problem!.Contains("Exception", StringComparison.Ordinal));
        Assert.IsFalse(result.Problem.Contains('!'));
    }

    [TestMethod, TestCategory("Unit")]
    public void Load_ByteOrderMark_IsValid()
    {
        using var folder = new TempFolder();
        var path = folder.Combine("settings.yaml");
        File.WriteAllBytes(path, [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes("dataPath: Data\n")]);

        var result = SettingsFile.Load(path);

        Assert.AreEqual(SettingsLoadStatus.Valid, result.Status);
        Assert.AreEqual("Data", result.StoredDataPath);
    }

    [TestMethod, TestCategory("Unit")]
    public void Load_LockedByAnotherProgram_IsUnreadable_AndFileIsUntouched()
    {
        using var folder = new TempFolder();
        var path = folder.Combine("settings.yaml");
        File.WriteAllText(path, "dataPath: Data\n", new UTF8Encoding(false));
        var before = File.ReadAllBytes(path);

        SettingsLoadResult result;
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            result = SettingsFile.Load(path);
        }

        Assert.AreEqual(SettingsLoadStatus.Unreadable, result.Status);
        StringAssert.Contains(result.Problem!, "another program");
        CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
    }

    [TestMethod, TestCategory("Unit")]
    public void CreateNew_WritesDataPathLine_AndNeverOverwrites()
    {
        using var folder = new TempFolder();
        var path = folder.Combine("Todo2026", "settings.yaml");

        var created = SettingsFile.CreateNew(path, "Data");
        var bytes = File.ReadAllBytes(path);
        var again = SettingsFile.CreateNew(path, "Other");

        Assert.AreEqual(SettingsWriteOutcome.Created, created.Outcome);
        Assert.AreEqual("dataPath: Data\n", Encoding.UTF8.GetString(bytes));
        Assert.AreEqual(SettingsWriteOutcome.AlreadyExists, again.Outcome);
        CollectionAssert.AreEqual(bytes, File.ReadAllBytes(path));
        Assert.AreEqual(0, Directory.GetFiles(Path.GetDirectoryName(path)!, "*.tmp").Length);
    }

    // Change Data Path 6 (T-06-15): the existing file is replaced as a whole, in the CreateNew format (UTF-8 without BOM, LF).
    [TestMethod, TestCategory("Unit")]
    public void Replace_RewritesAnExistingFile_InTheCreateNewFormat_AndLeavesNoTempFile()
    {
        using var folder = new TempFolder();
        var path = folder.Combine("Todo2026", "settings.yaml");
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(path, "Data").Outcome);

        var replaced = SettingsFile.Replace(path, "D:\\Other");

        Assert.AreEqual(SettingsWriteOutcome.Replaced, replaced.Outcome);
        Assert.IsNull(replaced.Problem);
        var load = SettingsFile.Load(path);
        Assert.AreEqual(SettingsLoadStatus.Valid, load.Status);
        Assert.AreEqual("D:\\Other", load.StoredDataPath);
        var bytes = File.ReadAllBytes(path);
        Assert.AreNotEqual(0xEF, bytes[0], "no byte order mark");
        Assert.IsFalse(Encoding.UTF8.GetString(bytes).Contains('\r', StringComparison.Ordinal), "LF line endings only");
        Assert.AreEqual(0, Directory.GetFiles(Path.GetDirectoryName(path)!, "*.tmp").Length);
    }

    [TestMethod, TestCategory("Unit")]
    public void Replace_OfAMissingFile_CreatesIt()
    {
        using var folder = new TempFolder();
        var path = folder.Combine("Todo2026", "settings.yaml");

        var replaced = SettingsFile.Replace(path, "Data");

        Assert.AreEqual(SettingsWriteOutcome.Replaced, replaced.Outcome);
        Assert.AreEqual("Data", SettingsFile.Load(path).StoredDataPath);
    }

    // A failed write leaves the old file intact and no temp file behind; the cause is a plain sentence.
    [TestMethod, TestCategory("Unit")]
    public void Replace_WhileTheFileIsLocked_Fails_KeepsTheOldContent_AndLeavesNoTempFile()
    {
        using var folder = new TempFolder();
        var path = folder.Combine("Todo2026", "settings.yaml");
        Assert.AreEqual(SettingsWriteOutcome.Created, SettingsFile.CreateNew(path, "Data").Outcome);
        var before = File.ReadAllBytes(path);

        SettingsWriteResult result;
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            result = SettingsFile.Replace(path, "D:\\Other");
        }

        Assert.AreEqual(SettingsWriteOutcome.Failed, result.Outcome);
        Assert.IsFalse(string.IsNullOrWhiteSpace(result.Problem));
        StringAssert.StartsWith(result.Problem!, "the settings file");
        CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
        Assert.AreEqual(0, Directory.GetFiles(Path.GetDirectoryName(path)!, "*.tmp").Length);
    }
}
