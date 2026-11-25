using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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

    // A left press on a row (EditItem.EditLink "Ctrl-click on the row", ui-ux-specs 2.4): with Ctrl down it edits that row and
    // returns true, so the caller marks the press handled and nothing else on the row (the caption, the grip of a later plan) sees
    // it. Without Ctrl it does nothing and returns false; the pencil keeps its own meaning. Public so a test calls it without real
    // input.
    public static bool HandleRowPreviewMouseDown(ItemPageViewModel page, LinkRowViewModel row, ModifierKeys modifiers)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(row);
        if (!modifiers.HasFlag(ModifierKeys.Control))
        {
            return false;
        }

        if (page.EditLinkRowCommand.CanExecute(row))
        {
            page.EditLinkRowCommand.Execute(row);
        }

        return true;
    }

    private void OnRowPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_page is { } page
            && sender is FrameworkElement { DataContext: LinkRowViewModel row }
            && HandleRowPreviewMouseDown(page, row, Keyboard.Modifiers))
        {
            e.Handled = true;
        }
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
