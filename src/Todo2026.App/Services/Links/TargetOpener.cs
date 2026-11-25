using System.IO;
using Todo2026.Core.Links;
using Todo2026.Core.Storage;

namespace Todo2026.App.Services.Links;

// What happened when a target was opened (Open LINK). Cancelled: the USER cancelled the confirmation for a file that runs code
// (plan 05-16), or a dialog was open so nothing was attempted.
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
// a worker (Task.Run), so a dead network share or a slow handler never freezes the page; the notice (and, from plan 05-16, the
// confirmation) is shown after the await, back on the caller's (UI) thread.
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

        // The confirmation for a file that runs code (Open LINK 3d, plan 05-16) belongs exactly here: after the existence and
        // containment checks, before the association query, on the UI thread.
        return await Task.Run(() => OpenFile(full));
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
