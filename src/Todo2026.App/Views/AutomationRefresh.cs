using System.Collections.Specialized;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Todo2026.App.Views;

// Keeps the UI Automation children of a dynamic list current (D-29, UI-07). An ItemsControl caches the children of its automation
// peer; an item added or removed after a client asked was missing until the client walked the raw view (the Phase 4 smoke:
// FindAll missed a badge right after its insert). With IsEnabled the list drops that cache after every change of its items, once
// the item containers are generated, so a client sees the new item at once.
//
// View logic only. Nothing is created for a client that never asked: the peer is looked up (UIElementAutomationPeer.FromElement),
// not made, so while no automation client is attached a change costs one queued no-op. The subscription lives on the control's own
// Items collection, which the control owns, so it holds nothing beyond the control's life; it is removed again when IsEnabled is
// cleared.
public static class AutomationRefresh
{
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.RegisterAttached(
        "IsEnabled", typeof(bool), typeof(AutomationRefresh), new PropertyMetadata(false, OnIsEnabledChanged));

    private static readonly DependencyProperty SubscriptionProperty = DependencyProperty.RegisterAttached(
        "Subscription", typeof(Subscription), typeof(AutomationRefresh), new PropertyMetadata(null));

    public static bool GetIsEnabled(ItemsControl list) => (bool)list.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(ItemsControl list, bool value) => list.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not ItemsControl list)
        {
            return;
        }

        if (list.GetValue(SubscriptionProperty) is Subscription existing)
        {
            existing.Dispose();
            list.ClearValue(SubscriptionProperty);
        }

        if (e.NewValue is true)
        {
            list.SetValue(SubscriptionProperty, new Subscription(list));
        }
    }

    // One list's subscription: a change of the items queues a single refresh (a burst of changes shares it).
    private sealed class Subscription : IDisposable
    {
        private readonly ItemsControl _list;
        private readonly INotifyCollectionChanged _items;
        private bool _refreshQueued;

        public Subscription(ItemsControl list)
        {
            _list = list;
            _items = list.Items;
            _items.CollectionChanged += OnItemsChanged;
        }

        public void Dispose() => _items.CollectionChanged -= OnItemsChanged;

        private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => QueueRefresh();

        // After the containers of the new items exist (Loaded priority runs after layout generated them), so the children the
        // peer rebuilds are the final ones and carry their names.
        private void QueueRefresh()
        {
            if (_refreshQueued)
            {
                return;
            }

            _refreshQueued = true;
            _list.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
            {
                _refreshQueued = false;
                if (UIElementAutomationPeer.FromElement(_list) is { } peer)
                {
                    peer.ResetChildrenCache();
                }
            });
        }
    }
}
