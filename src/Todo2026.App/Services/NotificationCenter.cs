using System.Collections.ObjectModel;
using Todo2026.Core.Storage;

namespace Todo2026.App.Services;

// D-23: an error notice (the failure style, the default) or an informational one (a calm pastel-blue banner without the error
// icon, so a completion can never be mistaken for a failure). Both stay until dismissed.
public enum NotificationKind
{
    Error,
    Info,
}

// One in-app notice. A class, not a record: two notices with the same text must stay distinct when dismissed.
public sealed class Notification(string title, string detail, NotificationKind kind = NotificationKind.Error, bool isTransient = false)
{
    public string Title { get; } = title;

    public string Detail { get; } = detail;

    public NotificationKind Kind { get; } = kind;

    // True for a confirmation that removes itself (ShowTransientInfo).
    public bool IsTransient { get; } = isTransient;
}

// The single notification mechanism (DC-09): non-modal, never auto-dismissed. Errors are the usual case; an informational
// notice reports a completed action whose result lives outside the window (Export ARCHIVE step 7, D-23).
public sealed class NotificationCenter
{
    public ObservableCollection<Notification> Items { get; } = [];

    public void ShowError(string title, string detail) => Items.Add(new Notification(title, detail));

    public void ShowInfo(string title, string detail) => Items.Add(new Notification(title, detail, NotificationKind.Info));

    // A calm confirmation of an action with nothing to read or fix ("Item copied"): an informational notice that dismisses itself
    // after lifetime. A newer one replaces an older one, so repeating the action never stacks banners. Without a synchronization
    // context to return to (no UI thread) it simply stays until dismissed.
    public void ShowTransientInfo(string title, string detail, TimeSpan lifetime)
    {
        foreach (var previous in Items.Where(item => item.IsTransient).ToList())
        {
            Items.Remove(previous);
        }

        var notice = new Notification(title, detail, NotificationKind.Info, isTransient: true);
        Items.Add(notice);

        if (SynchronizationContext.Current is { } context)
        {
            _ = Task.Delay(lifetime).ContinueWith(
                _ => context.Post(state => Dismiss((Notification)state!), notice),
                TaskScheduler.Default);
        }
    }

    // Used when a change was saved but the view could not re-read it: the notice must not claim the data is unchanged.
    // The single place of this text.
    public void ShowRefreshFailed(Exception failure) =>
        ShowError("The list could not be refreshed", StoreFailure.Describe(failure) + " Reopen the page to reload it.");

    public void Dismiss(Notification notification) => Items.Remove(notification);
}
