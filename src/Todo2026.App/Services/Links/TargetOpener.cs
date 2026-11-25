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
// Threading (ITEM-18 concurrency edge, T-5-15): the association query and the launch run on a worker (Task.Run), so a slow
// handler never freezes the page; the notice is shown after the await, back on the caller's (UI) thread.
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
            _ => new Result(OpenOutcome.Failed, "Opening files and folders is not available yet. " + _dataPath),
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
}
