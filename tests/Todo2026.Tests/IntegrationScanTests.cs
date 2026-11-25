using System.IO;
using System.Text.RegularExpressions;
using Todo2026.Tests.Support;

namespace Todo2026.Tests;

// INTEG-01: Windows decides which application opens a LINK. The code never names one: no shell, no Office application, no command
// interpreter, in code or in comments. These names live only in this file.
[TestClass]
public sealed partial class IntegrationScanTests
{
    // Matched case-insensitively as whole names: a letter, digit or underscore right before or after a name is part of another
    // identifier (SettingsWriteResult contains "swriter" and is not the LibreOffice Writer).
    [GeneratedRegex(
        @"(?<![A-Za-z0-9_])(explorer\.exe|winword|excel\.exe|outlook\.exe|olk\.exe|soffice|swriter|cmd\.exe|powershell\.exe)(?![A-Za-z0-9_])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ApplicationName();

    // The application names a text mentions, lower-cased, in order.
    private static List<string> ApplicationNamesIn(string text) =>
        [.. ApplicationName().Matches(text).Select(match => match.Value.ToLowerInvariant())];

    [TestMethod, TestCategory("Unit")]
    public void Source_NamesNoApplicationToLaunch()
    {
        var sourceRoot = Path.Combine(RepoRoot.Find(), "src");
        var sources = Directory.EnumerateFiles(sourceRoot, "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                        && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .ToList();
        Assert.IsTrue(sources.Count > 50, "the scan sees the source tree");

        var offenders = sources
            .Select(path => (Path: Path.GetRelativePath(sourceRoot, path), Names: ApplicationNamesIn(File.ReadAllText(path))))
            .Where(file => file.Names.Count > 0)
            .Select(file => $"{file.Path}: {string.Join(", ", file.Names)}")
            .ToList();

        Assert.AreEqual(0, offenders.Count, "Source names an application to launch (INTEG-01):\n" + string.Join("\n", offenders));
    }

    // The scan itself: it finds a planted name in code and in comments, in any case, and leaves identifiers that merely contain
    // the letters alone.
    [TestMethod, TestCategory("Unit")]
    [DataRow("Process.Start(\"WINWORD.EXE\", path);", "winword")]
    [DataRow("// falls back to explorer.exe for folders", "explorer.exe")]
    [DataRow("<!-- opens in Excel.exe -->", "excel.exe")]
    [DataRow("var shell = @\"C:\\Windows\\System32\\cmd.exe\";", "cmd.exe")]
    [DataRow("Start(\"powershell.exe\")", "powershell.exe")]
    [DataRow("new(\"outlook.exe\") or new(\"olk.exe\")", "outlook.exe|olk.exe")]
    [DataRow("soffice --writer; swriter", "soffice|swriter")]
    [DataRow("public sealed record SettingsWriteResult(string Swriterless);", "")]
    [DataRow("var winwordCount = 1; var myexplorer.exe = 0;", "")]
    public void ApplicationNamesIn_FindsWholeNamesOnly(string text, string expected)
    {
        Assert.AreEqual(expected, string.Join("|", ApplicationNamesIn(text)));
    }
}
