using System.Collections.ObjectModel;
using Todo2026.Core.Storage;

namespace Todo2026.App.Services;

// One in-app error notice. A class, not a record: two notices with the same text must stay distinct when dismissed.
public sealed class Notification(string title, string detail)
{
    public string Title { get; } = title;

    public string Detail { get; } = detail;
}

// The single error-notification mechanism (DC-09): non-modal, errors never auto-dismiss.
public sealed class NotificationCenter
{
    public ObservableCollection<Notification> Items { get; } = [];

    public void ShowError(string title, string detail) => Items.Add(new Notification(title, detail));

    // Used when a change was saved but the view could not re-read it: the notice must not claim the data is unchanged.
    // The single place of this text.
    public void ShowRefreshFailed(Exception failure) =>
        ShowError("The list could not be refreshed", StoreFailure.Describe(failure) + " Reopen the page to reload it.");

    public void Dismiss(Notification notification) => Items.Remove(notification);
}
