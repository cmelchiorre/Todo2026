using Todo2026.App.Services;

namespace Todo2026.App.Services.Links;

// What happened when a target was opened (Open LINK).
public enum OpenOutcome
{
    Launched,
    Refused,
    Missing,
    NoApplication,
    Cancelled,
    Failed,
}

// RED skeleton: compiles, opens nothing.
public sealed class TargetOpener(
    ITargetLauncher launcher,
    IFileAssociation associations,
    DialogHost dialogs,
    NotificationCenter notifications,
    string dataPath)
{
    public Task<OpenOutcome> OpenAsync(string target)
    {
        _ = (launcher, associations, dialogs, notifications, dataPath, target);
        return Task.FromResult(OpenOutcome.Cancelled);
    }
}
