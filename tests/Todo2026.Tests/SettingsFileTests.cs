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
}
