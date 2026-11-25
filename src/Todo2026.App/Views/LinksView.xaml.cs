using System.Windows.Controls;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views;

// The Links control of the ITEM PAGE (Add LINK to ITEM (Manual), Edit LINK). The rows and their commands live in the page view
// model (ItemPageViewModel.Links.cs); this view only holds the pointer gestures of the rows (architectural-decisions 1.3). The page
// is attached when it becomes the DataContext, and released when the view is unloaded.
public partial class LinksView : UserControl
{
    private ItemPageViewModel? _page;

    public LinksView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as ItemPageViewModel);
        Loaded += (_, _) => Attach(DataContext as ItemPageViewModel);
        Unloaded += (_, _) => Release();
    }

    private void Attach(ItemPageViewModel? page)
    {
        if (ReferenceEquals(page, _page))
        {
            return;
        }

        Release();
        _page = page;
    }

    private void Release() => _page = null;
}
