using Microsoft.Win32;
using Todo2026.App.Services.Links;

namespace Todo2026.Tests;

// The Windows answer to "is there an application?" (Open LINK 3a; D-17, code review CR-01). A handler is any default the shell
// would launch: a classic executable, or a packaged app (the new Outlook as the mailto handler) that has no executable but has a
// name. Unknown types and schemes stay "no application" (fail closed). The query seam lets the decision be tested without the
// machine's associations; two tests ask the real Windows query.
[TestClass]
public sealed class ShellFileAssociationTests
{
    private const int Executable = 2;
    private const int FriendlyAppName = 4;
    private const uint InitIgnoreUnknown = 0x400;
    private const uint IsProtocol = 0x1000;

    // CR-01: a protocol whose default is a packaged app has no classic executable (ERROR_NO_ASSOCIATION) but a friendly name
    // ("Outlook"): it has a handler.
    [TestMethod, TestCategory("Unit")]
    public void APackagedDefaultWithoutExecutable_ButWithAName_IsAHandler()
    {
        var association = new ShellFileAssociation((_, str, _) => str == FriendlyAppName);

        Assert.IsTrue(association.HasHandler("mailto"));
        Assert.IsTrue(association.HasHandler(".docx"));
    }

    [TestMethod, TestCategory("Unit")]
    public void AClassicExecutable_IsAHandler()
    {
        var association = new ShellFileAssociation((_, str, _) => str == Executable);

        Assert.IsTrue(association.HasHandler(".txt"));
    }

    // Nothing answers: no application (fail closed), and a query that throws means the same.
    [TestMethod, TestCategory("Unit")]
    public void NoAnswer_OrAFailingQuery_IsNoHandler()
    {
        Assert.IsFalse(new ShellFileAssociation((_, _, _) => false).HasHandler("mailto"));
        Assert.IsFalse(new ShellFileAssociation((_, _, _) => throw new InvalidOperationException("no shlwapi")).HasHandler(".txt"));
        Assert.IsFalse(new ShellFileAssociation((_, _, _) => true).HasHandler(" "), "blank text is never asked about");
    }

    // ASSOCF_INIT_IGNOREUNKNOWN on every query (else an unknown type reports OpenWith.exe); ASSOCF_IS_PROTOCOL for a scheme only.
    [TestMethod, TestCategory("Unit")]
    public void EveryQuery_IgnoresUnknownTypes_AndMarksASchemeAsAProtocol()
    {
        var flags = new List<(string Assoc, uint Flags)>();
        var association = new ShellFileAssociation((f, _, assoc) =>
        {
            flags.Add((assoc, f));
            return false;
        });

        association.HasHandler("mailto");
        association.HasHandler(".txt");

        Assert.IsTrue(flags.Count >= 2);
        Assert.IsTrue(flags.TrueForAll(entry => (entry.Flags & InitIgnoreUnknown) != 0), "ASSOCF_INIT_IGNOREUNKNOWN");
        Assert.IsTrue(flags.Where(entry => entry.Assoc == "mailto").All(entry => (entry.Flags & IsProtocol) != 0), "a scheme");
        Assert.IsTrue(flags.Where(entry => entry.Assoc == ".txt").All(entry => (entry.Flags & IsProtocol) == 0), "an extension");
    }

    // The real query: an extension and a scheme nobody registered have no application.
    [TestMethod, TestCategory("Unit")]
    public void TheWindowsQuery_ReportsNoHandler_ForAnUnknownExtensionAndScheme()
    {
        var association = new ShellFileAssociation();

        Assert.IsFalse(association.HasHandler(".todo2026-unknown-type"));
        Assert.IsFalse(association.HasHandler("todo2026-unknown-scheme"));
    }

    // CR-01 on a real machine: when the USER's mailto default is a packaged app (UserChoice ProgId "AppX..."), mailto has a handler.
    [TestMethod, TestCategory("Unit")]
    public void TheWindowsQuery_AcceptsAPackagedMailtoDefault()
    {
        using var choice = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\mailto\UserChoice");
        if (choice?.GetValue("ProgId") is not string progId || !progId.StartsWith("AppX", StringComparison.OrdinalIgnoreCase))
        {
            Assert.Inconclusive("The mailto default of this machine is not a packaged app.");
            return;
        }

        Assert.IsTrue(new ShellFileAssociation().HasHandler("mailto"), "packaged default " + progId);
    }
}
