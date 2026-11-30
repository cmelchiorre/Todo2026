using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Todo2026.App.Services;
using Todo2026.Core.Archive;
using Todo2026.Core.Tags;

namespace Todo2026.App.ViewModels;

public sealed partial class ArchivePageViewModel : ObservableObject, IDisposable
{
    private readonly ArchiveService _archive;
    private readonly TagService _tags;
    private readonly NotificationCenter _notifications;
    private readonly DialogHost _dialogs;
    private readonly PageNavigator _navigator;

    public ArchivePageViewModel(
        ArchiveService archive,
        TagService tags,
        SessionHistoryCommands history,
        NotificationCenter notifications,
        DialogHost dialogs,
        PageNavigator navigator)
    {
        _archive = archive;
        _tags = tags;
        _notifications = notifications;
        _dialogs = dialogs;
        _navigator = navigator;
        History = history;
    }

    public SessionHistoryCommands History { get; }

    public ObservableCollection<ArchiveCardViewModel> Items { get; } = [];

    public int TotalCount { get; private set; }

    public bool IsEmpty => TotalCount == 0;

    public void Refresh() => TotalCount = Items.Count;

    public void Dispose()
    {
    }
}
