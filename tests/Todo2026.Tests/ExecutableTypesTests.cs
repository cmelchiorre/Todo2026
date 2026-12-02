using Todo2026.Core.Links;

namespace Todo2026.Tests;

// The one list of file types that run code (Open LINK 3d; D-01, D-17): opening one asks for confirmation first.
[TestClass]
public sealed class ExecutableTypesTests
{
    // The examples D-01 names; the class extends them with the widely published high-risk types.
    private static readonly string[] D01List =
    [
        ".exe", ".com", ".bat", ".cmd", ".ps1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".msi", ".msp", ".scr", ".hta",
        ".cpl", ".lnk", ".reg", ".jar", ".msix", ".appx",
    ];

    [TestMethod, TestCategory("Unit")]
    public void TheD01List_IsASubsetOfAll()
    {
        var missing = D01List.Where(extension => !ExecutableTypes.All.Contains(extension, StringComparer.OrdinalIgnoreCase)).ToList();

        Assert.AreEqual(0, missing.Count, "missing from ExecutableTypes: " + string.Join(", ", missing));
    }

    [TestMethod, TestCategory("Unit")]
    public void RunsCode_IsTrueForEveryD01Extension_InAnyCase()
    {
        foreach (var extension in D01List)
        {
            Assert.IsTrue(ExecutableTypes.RunsCode(@"C:\x\setup" + extension), extension);
            Assert.IsTrue(ExecutableTypes.RunsCode(@"C:\x\SETUP" + extension.ToUpperInvariant()), extension.ToUpperInvariant());
        }
    }

    // Code review WR-02: the Outlook Level-1 types the first list missed, and .rdp, .img and .one (well-known phishing vectors: a
    // remote desktop that maps the USER's drives, disk images that bypass Mark-of-the-Web, OneNote embedding scripts).
    private static readonly string[] Wr02List =
    [
        ".py", ".pyc", ".pyo", ".pyw", ".pyz", ".pyzw", ".pl", ".cer", ".crt", ".der", ".iso", ".vhd", ".vhdx", ".img", ".mdb",
        ".mde", ".mda", ".mdt", ".mdw", ".mdz", ".msu", ".cab", ".wsb", ".appcontent-ms", ".grp", ".hpj", ".htc", ".mcf",
        ".printerexport", ".webpnp", ".rdp", ".one",
    ];

    [TestMethod, TestCategory("Unit")]
    public void TheWr02Types_RunCode()
    {
        var missing = Wr02List.Where(extension => !ExecutableTypes.RunsCode(@"C:\x\file" + extension)).ToList();

        Assert.AreEqual(0, missing.Count, "missing from ExecutableTypes: " + string.Join(", ", missing));
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(@"C:\x\a.docx")]
    [DataRow(@"C:\x\a.pdf")]
    [DataRow(@"C:\x\a.txt")]
    [DataRow(@"Files\2026\11\email-1.eml")]
    [DataRow(@"C:\x\README")]
    [DataRow("README")]
    [DataRow(@"C:\x\a.docm", DisplayName = "macro-enabled Office files are absent (Office asks itself)")]
    [DataRow(@"C:\x\a.exe.txt", DisplayName = "only the last extension counts")]
    [DataRow("")]
    public void RunsCode_IsFalseForDocumentsAndNamesWithoutExtension(string path) =>
        Assert.IsFalse(ExecutableTypes.RunsCode(path), path);

    // D-30, Phase 5 review IN-04: a shortcut is resolved by the shell itself, so only .lnk is handed over without an association
    // query, in any case; it still runs code (the confirmation stays).
    [TestMethod, TestCategory("Unit")]
    [DataRow(@"C:\x\Report.lnk")]
    [DataRow(@"C:\x\Report.LNK")]
    [DataRow(@"C:\x\Report.Lnk")]
    public void ResolvedByShell_IsTrueForAShortcut_InAnyCase_AndItStillRunsCode(string path)
    {
        Assert.IsTrue(ExecutableTypes.ResolvedByShell(path), path);
        Assert.IsTrue(ExecutableTypes.RunsCode(path), path);
    }

    [TestMethod, TestCategory("Unit")]
    [DataRow(@"C:\x\a.exe")]
    [DataRow(@"C:\x\a.cmd")]
    [DataRow(@"C:\x\a.url")]
    [DataRow(@"C:\x\a.txt")]
    [DataRow(@"C:\x\a.lnk.txt", DisplayName = "only the last extension counts")]
    [DataRow(@"C:\x\README")]
    [DataRow("")]
    public void ResolvedByShell_IsFalseForEveryOtherType(string path) =>
        Assert.IsFalse(ExecutableTypes.ResolvedByShell(path), path);

    [TestMethod, TestCategory("Unit")]
    public void All_HoldsLowerCaseExtensionsWithALeadingDot()
    {
        Assert.IsTrue(ExecutableTypes.All.Count >= D01List.Length);
        foreach (var extension in ExecutableTypes.All)
        {
            Assert.IsTrue(extension.StartsWith('.'), extension);
            Assert.AreEqual(extension.ToLowerInvariant(), extension);
        }
    }
}
