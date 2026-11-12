using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services;
using Todo2026.App.ViewModels.Dialogs;
using Todo2026.Core.Backlog;
using Todo2026.Core.Domain;
using Todo2026.Core.Storage;

namespace Todo2026.App.ViewModels;

public sealed partial class BacklogPageViewModel : ObservableObject
{
    private readonly BacklogService _service;
    private readonly BacklogRepository _backlog;
    private readonly DialogHost _dialogs;
    private readonly PageNavigator _navigator;
    private readonly NotificationCenter _notifications;

    public BacklogPageViewModel(
        BacklogService service,
        BacklogRepository backlog,
        DialogHost dialogs,
        PageNavigator navigator,
        NotificationCenter notifications)
    {
        _service = service;
        _backlog = backlog;
        _dialogs = dialogs;
        _navigator = navigator;
        _notifications = notifications;

        Items.CollectionChanged += OnItemsChanged;
        Refresh();
    }

    // One card per OPEN or SCHEDULED ITEM in the persisted current ordering (BKLG-01). Empty means no such ITEM (BKLG-02).
    public ObservableCollection<BacklogCardViewModel> Items { get; } = [];

    public bool IsEmpty => Items.Count == 0;

    public bool HasItems => Items.Count > 0;

    // Reads the BACKLOG and reconciles the card list against it: cards are moved, inserted or removed, never rebuilt,
    // so scroll position and containers survive. Reads only; nothing is written.
    public void Refresh()
    {
        var target = _backlog.GetOrderedBacklog();

        var ids = target.Select(item => item.Id).ToHashSet();
        for (var i = Items.Count - 1; i >= 0; i--)
        {
            if (!ids.Contains(Items[i].Id))
            {
                Items.RemoveAt(i);
            }
        }

        for (var i = 0; i < target.Count; i++)
        {
            var item = target[i];
            if (i < Items.Count && Items[i].Id == item.Id)
            {
                Items[i].Update(item);
                continue;
            }

            var from = IndexOfCard(item.Id, i + 1);
            if (from >= 0)
            {
                Items.Move(from, i);
                Items[i].Update(item);
            }
            else
            {
                Items.Insert(i, new BacklogCardViewModel(item));
            }
        }
    }

    [RelayCommand]
    private async Task NewItemAsync()
    {
        var result = await _dialogs.ShowAsync(new CaptureItemDialogViewModel());
        if (result is null)
        {
            return;
        }

        Item item;
        try
        {
            item = _service.Create(result.Title, result.Description);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _notifications.ShowError("The ITEM could not be created", StoreFailure.Describe(ex) + " Your data is unchanged.");
            Refresh();
            return;
        }

        // Create New ITEM step 7: the new ITEM opens on the ITEM PAGE.
        Refresh();
        _navigator.OpenItem(item.Id);
    }

    private int IndexOfCard(Guid id, int startAt)
    {
        for (var i = startAt; i < Items.Count; i++)
        {
            if (Items[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasItems));
    }
}
