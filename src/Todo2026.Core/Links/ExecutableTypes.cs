namespace Todo2026.Core.Links;

// The one list of file types that run code when opened (Open LINK 3d; D-01, D-17): opening one asks the USER for confirmation
// first. It is a prompt, never a block, so a false positive costs one click and a miss only skips one confirmation (opening
// still needs an associated application).
//
// [ASSUMED] The list extends the examples of D-01 with the widely published high-risk sets (Attachment Manager, Outlook blocked
// attachments; research Pattern 5): the official tables could not be read in machine-readable form. D-17 makes it a starting
// list in one class with one test. Macro-enabled Office files (.docm, .xlsm, ...) are deliberately absent: Office asks itself.
// Code review WR-02 completed it with the Outlook Level-1 types the first list missed (Python and Perl scripts, certificates,
// disk images that bypass Mark-of-the-Web, Access databases and objects, update packages and cabinets, Windows Sandbox files,
// ...) and with .rdp (a remote desktop that maps the USER's drives), .img and .one. Two Level-1 types stay absent on purpose:
// .tmp and .pst are data files, not code, and a prompt on every temporary file or mail store would teach the USER to click through.
//
// Folder before extension is the caller's rule: a folder named x.exe never prompts (plan 05-04).
public static class ExecutableTypes
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".ade", ".adp", ".app", ".application", ".appinstaller", ".appref-ms", ".appx", ".appxbundle", ".bas", ".bat", ".chm",
        ".cmd", ".com", ".cpl", ".csh", ".diagcab", ".diagpkg", ".exe", ".fxp", ".gadget", ".hlp", ".hta", ".inf", ".ins",
        ".isp", ".its", ".jar", ".jnlp", ".js", ".jse", ".ksh", ".library-ms", ".lnk", ".msc", ".msh", ".msh1", ".msh2",
        ".mshxml", ".msh1xml", ".msh2xml", ".msi", ".msix", ".msixbundle", ".msp", ".mst", ".ops", ".pif", ".plg", ".prf",
        ".prg", ".ps1", ".ps1xml", ".ps2", ".ps2xml", ".psc1", ".psc2", ".psd1", ".psm1", ".reg", ".scf", ".scr", ".search-ms",
        ".searchconnector-ms", ".settingcontent-ms", ".sct", ".shb", ".shs", ".theme", ".themepack", ".url", ".vb", ".vbe",
        ".vbp", ".vbs", ".vsmacros", ".vsw", ".website", ".ws", ".wsc", ".wsf", ".wsh", ".xbap", ".xll", ".xnk",

        // Code review WR-02.
        ".appcontent-ms", ".asp", ".aspx", ".asx", ".bgi", ".cab", ".cer", ".cnt", ".crt", ".der", ".grp", ".hpj", ".htc",
        ".img", ".iso", ".mad", ".maf", ".mag", ".mam", ".maq", ".mar", ".mas", ".mat", ".mau", ".mav", ".maw", ".mcf", ".mda",
        ".mdb", ".mde", ".mdt", ".mdw", ".mdz", ".msu", ".one", ".osd", ".pcd", ".pl", ".printerexport", ".psdm1", ".pssc",
        ".py", ".pyc", ".pyo", ".pyw", ".pyz", ".pyzw", ".rdp", ".udl", ".vhd", ".vhdx", ".webpnp", ".wsb",
    };

    public static IReadOnlyCollection<string> All => Extensions;

    // True when the last extension of the path is in the list (a.exe.txt is a text file; README has no extension).
    public static bool RunsCode(string path)
    {
        var extension = Path.GetExtension(path ?? "");
        return extension.Length > 0 && Extensions.Contains(extension);
    }

    // D-30, Phase 5 review IN-04: true for a shortcut (.lnk). The shell resolves a shortcut to its own target, and the association
    // query reports no application for .lnk (probed in Phase 5: 0x80070483), so a shortcut is launched without the query. It stays
    // in the list above: a shortcut can start any program, so it keeps the "Open this file?" confirmation (Open LINK 3d).
    public static bool ResolvedByShell(string path) =>
        string.Equals(Path.GetExtension(path ?? ""), ".lnk", StringComparison.OrdinalIgnoreCase);
}
