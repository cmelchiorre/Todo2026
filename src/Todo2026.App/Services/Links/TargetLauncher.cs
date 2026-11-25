using System.Diagnostics;

namespace Todo2026.App.Services.Links;

// Hands a checked target to the operating system (INTEG-01). The seam exists so tests never launch anything: every test uses a
// fake that records the target. Only TargetOpener calls it, after its checks.
public interface ITargetLauncher
{
    // Starts the target through the shell's default handler. Throws what the shell throws (Win32Exception for a missing file
    // or a broken path, InvalidOperationException for an empty name); the opener turns that into a notice (Open LINK 3b).
    void Start(string target);
}

// The real launcher: the shell's default handler opens a URL in the default browser, a folder in Explorer and a file in the
// application associated with its type. No application path or name is written anywhere (INTEG-01).
//
// Why the opener asks IFileAssociation first (research F1, D-17): for a file type or a URL scheme without an association,
// Process.Start with UseShellExecute does NOT fail. It opens the Windows "Open with" chooser and returns success, so a launch
// alone can never report "no application is associated" (Open LINK 3a).
public sealed class ShellTargetLauncher : ITargetLauncher
{
    public void Start(string target) =>
        Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })?.Dispose();
}
