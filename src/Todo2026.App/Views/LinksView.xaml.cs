using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Todo2026.App.Services.Drops;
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

    // The check of the drag over the control, computed when it enters; null while no drag is over it.
    private DropCheck? _dragCheck;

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

    // The automation id of the row's "x" (EditItem.RemoveLink), so a press on it is told apart from a press on the row body.
    public const string RemoveButtonId = "ItemPage.Link.Remove";

    // A left press on a row (EditItem.EditLink "Ctrl-click on the row", ui-ux-specs 2.4): with Ctrl down it edits that row and
    // returns true, so the caller marks the press handled and nothing else on the row (the caption, the grip) sees
    // it. Without Ctrl it does nothing and returns false; the pencil keeps its own meaning. A press whose source is the row's "x"
    // (EditItem.RemoveLink) is never the Edit gesture: it returns false and the "x" keeps its meaning (plan 05-08). Public so a
    // test calls it without real input.
    public static bool HandleRowPreviewMouseDown(
        ItemPageViewModel page, LinkRowViewModel row, ModifierKeys modifiers, DependencyObject? source = null)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(row);
        if (!modifiers.HasFlag(ModifierKeys.Control) || IsInsideRemoveButton(source))
        {
            return false;
        }

        if (page.EditLinkRowCommand.CanExecute(row))
        {
            page.EditLinkRowCommand.Execute(row);
        }

        return true;
    }

    // True when the source of a press is the "x" of a row or lies inside it (its icon). The walk stops at the row's LinksView.
    private static bool IsInsideRemoveButton(DependencyObject? source)
    {
        for (var node = source; node is not null and not LinksView; node = ParentOf(node))
        {
            if (node is ButtonBase button && AutomationProperties.GetAutomationId(button) == RemoveButtonId)
            {
                return true;
            }
        }

        return false;
    }

    private static DependencyObject? ParentOf(DependencyObject node) =>
        node is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);

    // The drag effect of a check (D-18): Copy for an acceptable drop AND for a recognisable one the drop will refuse, so OLE still
    // calls Drop and the D-09 notice can be shown (research Pitfall 6: None suppresses Drop); None only for data with none of the
    // known formats. Public so a test calls it without a real drag (DragEventArgs cannot be constructed).
    public static DragDropEffects EffectFor(DropCheck check) =>
        check == DropCheck.Nothing ? DragDropEffects.None : DragDropEffects.Copy;

    // D-10: true while an acceptable drag is over the Links control; a style trigger of the root Border then shows the accent border
    // (in the reserved Border.Focus thickness, so nothing moves) and the pale blue fill.
    public static readonly DependencyProperty IsDropHighlightedProperty = DependencyProperty.Register(
        nameof(IsDropHighlighted), typeof(bool), typeof(LinksView), new PropertyMetadata(false));

    public bool IsDropHighlighted
    {
        get => (bool)GetValue(IsDropHighlightedProperty);
        private set => SetValue(IsDropHighlightedProperty, value);
    }

    // The drag event handlers delegate to these, which tests call directly (DragEventArgs cannot be constructed). The check is
    // computed once when the drag enters and kept until it leaves or drops (the data does not change during a drag).
    public DragDropEffects EnterDrag(IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        _dragCheck = _page is { } page ? page.CheckDrop(data) : DropCheck.Nothing;
        IsDropHighlighted = _dragCheck == DropCheck.Acceptable;
        return EffectFor(_dragCheck.Value);
    }

    public DragDropEffects OverDrag(IDataObject data) => _dragCheck is { } check ? EffectFor(check) : EnterDrag(data);

    public void LeaveDrag()
    {
        _dragCheck = null;
        IsDropHighlighted = false;
    }

    // The drop: the page reads the data object synchronously before its first await (INTEG-02), so the call is only started here;
    // Drop returns while the dialog is open and the drag source is released at once. Nothing of the data object is kept. Reading a
    // dragged mail calls into the source process (Outlook renders the message on request) and can take a moment, so the wait cursor
    // is shown for exactly that synchronous part: when DropAsync returns its task, the read is over (research "Threading and slow
    // sources", T-5-35). The rest of the drop runs on, observed by ObserveDropAsync: a failure after the first await is reported.
    public DragDropEffects DropData(IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var effect = OverDrag(data);
        LeaveDrag();
        if (_page is { } page)
        {
            var previous = Mouse.OverrideCursor;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                _ = ObserveDropAsync(page.DropAsync(data), page);
            }
            finally
            {
                Mouse.OverrideCursor = previous;
            }
        }

        return effect;
    }

    // D-30, Phase 5 IN-08 (05-SECURITY R-2): the drop task was discarded, so a failure after its first await (a dialog host or an
    // edit that throws) was lost in an unobserved task. This awaits it and reports any failure through the page; it never faults,
    // so discarding the observer's own task is safe. Public (like the other helpers of this view) so a test drives it with a task.
    public static async Task ObserveDropAsync(Task drop, ItemPageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(drop);
        ArgumentNullException.ThrowIfNull(page);
        try
        {
            await drop;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            page.ReportDropFailure(ex);
        }
    }

    private void OnDragEnter(object sender, DragEventArgs e)
    {
        e.Effects = EnterDrag(e.Data) & e.AllowedEffects;
        e.Handled = true;
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = OverDrag(e.Data) & e.AllowedEffects;
        e.Handled = true;
    }

    // DragLeave and DragEnter also bubble up from the children as the pointer moves between them. WPF raises the leave of the old
    // element and the enter of the new one in the same pass, so clearing here and checking again on the enter shows no flicker,
    // and a drag that leaves the window always clears the highlight.
    private void OnDragLeave(object sender, DragEventArgs e)
    {
        LeaveDrag();
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        e.Effects = DropData(e.Data) & e.AllowedEffects;
        e.Handled = true;
    }

    private void OnRowPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_page is { } page
            && sender is FrameworkElement { DataContext: LinkRowViewModel row }
            && HandleRowPreviewMouseDown(page, row, Keyboard.Modifiers, e.OriginalSource as DependencyObject))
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
        LeaveDrag();
        Reorder?.Detach();
        Reorder = null;
        _page = null;
    }
}
