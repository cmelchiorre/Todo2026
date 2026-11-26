using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;
using Todo2026.App.Views.Reorder;

namespace Todo2026.App.Views;

// The Links control of the ITEM PAGE (Add LINK to ITEM (Manual), Edit LINK, Order LINKS). The rows and their commands live in the
// page view model (ItemPageViewModel.Links.cs); this view only holds the pointer gestures of the rows (architectural-decisions
// 1.3): the Ctrl+Click of a row and the drag of its grip (EditItem.MoveLink). The page is attached when it becomes the
// DataContext, and released when the view is unloaded; the drag controller lives exactly as long as the attachment.
public partial class LinksView : UserControl
{
    private ItemPageViewModel? _page;

    // The drag of the LINK rows by their grips (ITEM-17, D-07); null while no page is attached. Public so a test can detach it
    // and drive its own controller with a scripted pointer.
    public LinkReorderController? Reorder { get; private set; }

    public LinksView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as ItemPageViewModel);
        Loaded += (_, _) => Attach(DataContext as ItemPageViewModel);
        Unloaded += (_, _) => Release();
    }

    // A left press on a row (EditItem.EditLink "Ctrl-click on the row", ui-ux-specs 2.4): with Ctrl down it edits that row and
    // returns true, so the caller marks the press handled and nothing else on the row (the caption, the grip) sees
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

    public static DragDropEffects EffectFor(Todo2026.App.Services.Drops.DropCheck check) => DragDropEffects.None;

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
        if (page is not null)
        {
            Reorder = new LinkReorderController(Scroller, Rows, page.MoveLink, page: page);
        }
    }

    private void Release()
    {
        Reorder?.Detach();
        Reorder = null;
        _page = null;
    }
}
