using System.Collections.ObjectModel;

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

    public void Dismiss(Notification notification) => Items.Remove(notification);
}
