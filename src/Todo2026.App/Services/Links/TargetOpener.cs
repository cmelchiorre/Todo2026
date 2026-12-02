using System.IO;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;

namespace Todo2026.App.Services.Links;

// What happened when a target was opened (Open LINK). Cancelled: the USER cancelled the confirmation for a file that runs code
// (Open LINK 3d), or a dialog was open so nothing was attempted.
public enum OpenOutcome
{
    Launched,
    Refused,
    Missing,
    NoApplication,
    Cancelled,
    Failed,
}

// The one open policy for stored targets (Open LINK; ITEM-18, INTEG-01, D-01, D-04, D-17): classify, contain, exist, confirm,
// associate, launch. The check at open time is the authoritative one, because stored data can be replaced (D-02). Every refusal
// and failure is the three-part notice "The link could not be opened", the plain cause, "Your data is unchanged."; nothing
// here reads or writes an ITEM.
//
// Threading (ITEM-18 concurrency edge, T-5-15): the existence and final-path checks, the association query and the launch run on
// a worker (Task.Run), so a dead network share or a slow handler never freezes the page; the notice and the confirmation for a
// file that runs code are shown after the await, back on the caller's (UI) thread.
public sealed class TargetOpener
{
    public const string NoticeTitle = "The link could not be opened";
    private const string Unchanged = " Your data is unchanged.";

    private readonly ITargetLauncher _launcher;
    private readonly IFileAssociation _associations;
    private readonly DialogHost _dialogs;
    private readonly NotificationCenter _notifications;
    private readonly string _dataPath;

    public TargetOpener(
        ITargetLauncher launcher,
        IFileAssociation associations,
        DialogHost dialogs,
        NotificationCenter notifications,
        string dataPath)
    {
        _launcher = launcher;
        _associations = associations;
        _dialogs = dialogs;
        _notifications = notifications;
        _dataPath = dataPath;
    }

    public async Task<OpenOutcome> OpenAsync(string target)
    {
        // Never behind an open dialog: the commands that call this are off then anyway; a caller that slips through opens nothing.
        if (_dialogs.IsOpen)
        {
            return OpenOutcome.Cancelled;
        }

        var classified = TargetClassifier.Classify(target);
        var result = classified.Kind switch
        {
            TargetKind.Refused => new Result(OpenOutcome.Refused, classified.RefusalReason ?? TargetClassifier.Empty),
            TargetKind.WebAddress => await Task.Run(() => OpenAddress(classified)),
            _ => await OpenPathAsync(classified),
        };

        if (result.Outcome is not OpenOutcome.Launched and not OpenOutcome.Cancelled)
        {
            _notifications.ShowError(NoticeTitle, result.Cause + Unchanged);
        }

        return result.Outcome;
    }

    // Create FILE and add LINK 4 (D-17): true when an application is associated with the extension (".docx"). The same fail-closed
    // query as Open LINK 3a, asked BEFORE anything is created, so the USER never gets a file no application opens, nor the "Open
    // with" chooser (T-5-34).
    public bool HasApplicationFor(string extension) => !string.IsNullOrEmpty(extension) && HasHandler(extension);

    // Create FILE and add LINK 6: hands a file the application has just created to the shell, on a worker. Returns null when it
    // was started, else the plain cause; the caller owns the notice (it also removes the file). The file is ours and was just
    // written, so none of the open checks for stored targets apply; the caller has already checked the association.
    public async Task<string?> StartCreatedAsync(string fullPath)
    {
        ArgumentException.ThrowIfNullOrEmpty(fullPath);
        var result = await Task.Run(() => Launch(fullPath));
        return result.Outcome == OpenOutcome.Launched ? null : result.Cause;
    }

    // http and https always have the default browser: they launch without a pre-check. Any other allowed scheme (mailto) is
    // asked about first, because the shell would show "Open with" for a scheme nobody handles (D-17).
    private Result OpenAddress(TargetClass address)
    {
        if (address.Scheme is not ("http" or "https") && !HasHandler(address.Scheme ?? ""))
        {
            return new Result(OpenOutcome.NoApplication, $"No application is set up for {address.Scheme} addresses.");
        }

        return Launch(address.Path);
    }

    // A local or managed file or folder, in the order of research Pattern 5 (D-01, D-17): resolve and contain the text, then on a
    // worker: exists (2a), folder first (a folder opens without an association and without the code prompt, even one named
    // x.exe), the final path of a managed target inside Files\ (3c), then for a file the association (3a) and the launch (3b).
    // The existence and final-path checks never run on the UI thread: a dead UNC share must not freeze the page (T-5-15).
    private async Task<Result> OpenPathAsync(TargetClass path)
    {
        var managed = path.Kind == TargetKind.ManagedFile;
        if (!TryLocate(path, managed, out var full))
        {
            return new Result(OpenOutcome.Refused, managed ? TargetClassifier.OutsideManagedFiles : TargetClassifier.NotAFullPath);
        }

        var found = await Task.Run(() => Inspect(full, managed));
        if (found.Failure is { } failure)
        {
            return failure;
        }

        if (found.IsFolder)
        {
            return await Task.Run(() => Launch(full));
        }

        // Open LINK 3d (D-01, D-17): a file that runs code is opened only after the USER confirms it, after the existence and
        // containment checks and before the association query. This continuation is back on the caller's (UI) thread.
        if (ExecutableTypes.RunsCode(full) && !await ConfirmRunsCodeAsync(full))
        {
            return new Result(OpenOutcome.Cancelled, "");
        }

        // D-30, IN-04: the shell resolves a shortcut itself, so it goes to the shell without the association query, which has no
        // answer for .lnk. The confirmation above has already been given.
        if (ExecutableTypes.ResolvedByShell(full))
        {
            return await Task.Run(() => Launch(full));
        }

        return await Task.Run(() => OpenFile(full));
    }

    // The confirmation gives the initial focus to Cancel, so a reflex Enter on an unread dialog runs nothing. Cancel, Esc and
    // every dismissal complete with false. A dialog the USER opened while the worker checked the file is never stacked on: the
    // open is then simply not attempted (the command is disabled behind a dialog anyway; ITEM-18 concurrency edge).
    private async Task<bool> ConfirmRunsCodeAsync(string full)
    {
        if (_dialogs.IsOpen)
        {
            return false;
        }

        var confirmation = new ConfirmationDialogViewModel(
            "Open this file?",
            $"{Path.GetFileName(full)} can run programs on this computer. Open it only if you trust it.",
            "Open")
        {
            FocusCancelFirst = true,
        };

        return await _dialogs.ShowAsync(confirmation);
    }

    // The full path of the target. A local path is already complete (the classifier checked it); GetFullPath only normalises
    // its separators. A managed target resolves against the Data Path and must stay inside <DataPath>\Files\ (text check).
    private bool TryLocate(TargetClass path, bool managed, out string full)
    {
        full = "";
        try
        {
            if (managed)
            {
                return ManagedPath.TryResolve(_dataPath, path.Path, out full);
            }

            full = Path.GetFullPath(path.Path);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false; // a Data Path that is not complete, or text the framework cannot normalise: never opened
        }
    }

    private Found Inspect(string full, bool managed)
    {
        var isFolder = Directory.Exists(full);
        if (!isFolder && !File.Exists(full))
        {
            return new Found(new Result(OpenOutcome.Missing, $"The file or folder does not exist: {full}."), false);
        }

        if (managed && !IsInsideManagedFiles(full))
        {
            return new Found(new Result(OpenOutcome.Refused, TargetClassifier.OutsideManagedFiles), isFolder);
        }

        return new Found(null, isFolder);
    }

    // The final path of the target (junctions followed) must lie inside the final path of <DataPath>\Files\ (T-5-12). Either
    // path that cannot be read counts as outside: fail closed.
    private bool IsInsideManagedFiles(string full)
    {
        if (!FinalPath.TryGet(full, out var real) || !FinalPath.TryGet(Path.GetFullPath(ManagedPath.FilesFolder, _dataPath), out var root))
        {
            return false;
        }

        var prefix = root.TrimEnd('\\') + "\\";
        return real.Length > prefix.Length && real.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    // Open LINK 3a: a file is started only when an application is associated with its extension; an extension-less file has none.
    private Result OpenFile(string full)
    {
        var extension = Path.GetExtension(full);
        if (extension.Length == 0)
        {
            return new Result(OpenOutcome.NoApplication, "No application is associated with files without an extension.");
        }

        if (!HasHandler(extension))
        {
            return new Result(OpenOutcome.NoApplication, $"No application is associated with {extension} files.");
        }

        return Launch(full);
    }

    // Fail closed: a query that throws means "no application" (D-17).
    private bool HasHandler(string extensionOrProtocol)
    {
        try
        {
            return _associations.HasHandler(extensionOrProtocol);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return false;
        }
    }

    // Open LINK 3b: whatever the shell throws becomes the plain cause.
    private Result Launch(string what)
    {
        try
        {
            _launcher.Start(what);
            return new Result(OpenOutcome.Launched, "");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return new Result(OpenOutcome.Failed, StoreFailure.Describe(ex));
        }
    }

    private readonly record struct Result(OpenOutcome Outcome, string Cause);

    // What the worker found about a path: a failure to report, or whether it is a folder.
    private readonly record struct Found(Result? Failure, bool IsFolder);
}
