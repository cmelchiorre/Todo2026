using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views;

public partial class BacklogPageView : UserControl
{
    public BacklogPageView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    // Follows the current view model only: the old one is unsubscribed, so a replaced page never drives this view.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is BacklogPageViewModel old)
        {
            old.RevealRequested -= OnRevealRequested;
        }

        if (e.NewValue is BacklogPageViewModel current)
        {
            current.RevealRequested += OnRevealRequested;
        }
    }

    private void OnRevealRequested(object? sender, Guid itemId)
    {
        // A card that was just re-inserted has no container until the next layout pass (research Pitfall 10).
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => Reveal(itemId)));
    }

    private void Reveal(Guid itemId)
    {
        if (DataContext is not BacklogPageViewModel page)
        {
            return;
        }

        var card = page.Items.FirstOrDefault(candidate => candidate.Id == itemId);
        if (card is null || CardList.ItemContainerGenerator.ContainerFromItem(card) is not FrameworkElement container)
        {
            return;
        }

        container.BringIntoView();
        if (FindCardView(container) is { } cardView)
        {
            cardView.PlayHighlight();
        }
    }

    private static BacklogCardView? FindCardView(DependencyObject root)
    {
        if (root is BacklogCardView found)
        {
            return found;
        }

        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
        for (var i = 0; i < count; i++)
        {
            var match = FindCardView(System.Windows.Media.VisualTreeHelper.GetChild(root, i));
            if (match is not null)
            {
                return match;
            }
        }

        return null;
    }
}
