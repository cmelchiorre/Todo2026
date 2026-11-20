using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;
using Todo2026.Core.Actions;

namespace Todo2026.App.Views;

// The prompt of an empty Contents editor, drawn as text on its own surface. It is deliberately not a TextBlock: the ITEM PAGE
// column holds no text but the fields and the Title-required message (ui-ux-specs 1.11), and a placeholder is part of its field.
public sealed class ContentsPrompt : Control
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text), typeof(string), typeof(ContentsPrompt),
        new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public ContentsPrompt()
    {
        // Never a Tab stop and never focused: it is a label painted over the editor.
        Focusable = false;
        IsTabStop = false;
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    private FormattedText Format() => new(
        Text,
        CultureInfo.CurrentUICulture,
        FlowDirection,
        new Typeface(FontFamily, FontStyle, FontWeight, FontStretch),
        FontSize,
        Foreground,
        VisualTreeHelper.GetDpi(this).PixelsPerDip);

    protected override Size MeasureOverride(Size constraint)
    {
        var text = Format();
        return new Size(Math.Ceiling(text.WidthIncludingTrailingWhitespace), Math.Ceiling(text.Height));
    }

    protected override void OnRender(DrawingContext drawingContext) => drawingContext.DrawText(Format(), new Point(0, 0));
}

// The Contents editor of the ITEM PAGE. It owns the RichTextBox and hands its document to the page view model only on demand
// (IContentsEditor.Serialize): the view model never sees a WPF type. XamlWriter.Save costs 17-557 ms (research spike), so the
// editor never serializes per keystroke: TextChanged only marks the Contents dirty and restarts a debounce, and the page forces
// the sync at Save, Close, Undo, Redo and when the editor loses the focus.
public partial class ContentsEditorView : UserControl, IContentsEditor
{
    // How long the typing must rest before the document is serialized into the draft.
    private static readonly TimeSpan SyncDelay = TimeSpan.FromMilliseconds(300);

    private readonly DispatcherTimer _syncTimer = new() { Interval = SyncDelay };
    private readonly List<KeyBinding> _linkBindings = [];
    private ItemPageViewModel? _page;

    // True while the document is being replaced from the draft: the TextChanged of the load is not an edit of the USER.
    private bool _loading;

    public ContentsEditorView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as ItemPageViewModel);
        Loaded += (_, _) => Attach(DataContext as ItemPageViewModel);
        Unloaded += (_, _) => Release();
        _syncTimer.Tick += (_, _) => RunSyncTick();

        Editor.TextChanged += OnTextChanged;
        DataObject.AddPastingHandler(Editor, (_, e) => FilterToPlainText(e));

        // D-04: all the typing and formatting of one focus visit is one page-history step; native undo never reaches back
        // across a visit.
        Editor.GotKeyboardFocus += (_, _) => _page?.BeginTextEdit(ItemTextField.Contents);
        Editor.LostKeyboardFocus += OnLostKeyboardFocus;
    }

    // Paste and drop keep the text and nothing else (D-OPEN-4, T-4-03). Formatting from Word or a web page bloats the stored
    // document, and an image (InlineUIContainer) or a file neither passes the whitelist nor survives serialization, so the data
    // object is replaced by a text-only one and applied as UnicodeText; with no text at all the command is cancelled. The same
    // handler sees a drag-drop insertion. Public and static so the tests call it with a constructed DataObjectPastingEventArgs
    // and never touch the system clipboard.
    public static void FilterToPlainText(DataObjectPastingEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        var source = e.SourceDataObject;
        var text = source.GetDataPresent(DataFormats.UnicodeText, true)
            ? source.GetData(DataFormats.UnicodeText, true) as string
            : source.GetDataPresent(DataFormats.Text, true) ? source.GetData(DataFormats.Text, true) as string : null;
        if (string.IsNullOrEmpty(text))
        {
            e.CancelCommand();
            return;
        }

        e.DataObject = new DataObject(DataFormats.UnicodeText, text);
        e.FormatToApply = DataFormats.UnicodeText;
    }

    public string Serialize() => ContentsCodec.Serialize(Editor.Document);

    // Edit ITEM Contents 3a / 3b: the embedded link at the selection, or the selected text as the caption of a new one. A new
    // link remembers its selection as a tracked range, so it is replaced even if the selection moves while the dialog is open.
    public LinkContext GetLinkContext()
    {
        var selection = Editor.Selection;
        if (ContentsLinks.FindLink(selection) is { } link)
        {
            return new LinkContext(ContentsLinks.CaptionOf(link), ContentsLinks.TargetOf(link), true, link);
        }

        return new LinkContext(ContentsLinks.SelectedCaption(selection), "", false, new TextRange(selection.Start, selection.End));
    }

    // The link is not typing: the loading guard keeps the Contents from being marked dirty, because the page records the link as
    // its own history step and takes the serialized document itself. The native undo is emptied afterwards, so a native Ctrl+Z
    // cannot reach back across the page step (D-04 of Phase 3); this runs outside the change block of the edit, as it must.
    public void ApplyLink(LinkContext context, string caption, string target)
    {
        ArgumentNullException.ThrowIfNull(context);
        _loading = true;
        try
        {
            if (context.Handle is Hyperlink link)
            {
                ContentsLinks.Replace(Editor, link, caption, target);
            }
            else
            {
                if (context.Handle is TextRange range)
                {
                    Editor.Selection.Select(range.Start, range.End);
                }

                ContentsLinks.Insert(Editor, caption, target);
            }
        }
        finally
        {
            _loading = false;
        }

        _syncTimer.Stop();
        UpdatePrompt();
        ResetNativeUndo();
    }

    // The debounce tick; public so a test can run it without waiting for the timer.
    public void RunSyncTick()
    {
        _syncTimer.Stop();
        _page?.SyncContents();
    }

    private void Attach(ItemPageViewModel? page)
    {
        if (ReferenceEquals(page, _page))
        {
            return;
        }

        Release();
        if (page is null)
        {
            return;
        }

        _page = page;

        // Ctrl+K on the editor view only (the registry row EditItem.EditContent:EditLink has this one surface): a KeyBinding made
        // from the row, never written by hand (DC-10).
        foreach (var binding in ActionKeyBindings.CreateScoped(ActionRegistry.EditItemEditLink, page.EditLinkCommand))
        {
            InputBindings.Add(binding);
            _linkBindings.Add(binding);
        }

        page.AttachContentsEditor(this);
        page.DraftRestored += OnDraftRestored;
        page.Saved += OnSaved;
        page.NativeUndoRequested += OnNativeUndoRequested;
        page.NativeRedoRequested += OnNativeRedoRequested;
        LoadDocument(page.Draft.Contents);
        ScheduleNativeUndoReset();
    }

    // Lets go of the page: what is typed is not lost (synced first), every handler is removed and the timer stops.
    private void Release()
    {
        _syncTimer.Stop();
        if (_page is not { } page)
        {
            return;
        }

        page.SyncContents();
        page.DraftRestored -= OnDraftRestored;
        page.Saved -= OnSaved;
        page.NativeUndoRequested -= OnNativeUndoRequested;
        page.NativeRedoRequested -= OnNativeRedoRequested;
        page.AttachContentsEditor(null);
        foreach (var binding in _linkBindings)
        {
            InputBindings.Remove(binding);
        }

        _linkBindings.Clear();
        _page = null;
    }

    // Replaces the document by the stored string. Nothing in it is an edit of the USER, so the dirty flag stays as it is; that
    // holds for the plain-text fallback too, which is why the draft keeps the stored string until the USER types (T-4-04).
    private void LoadDocument(string xaml)
    {
        _loading = true;
        var readable = false;
        string? cause = null;
        try
        {
            readable = ContentsCodec.TryLoad(xaml, out var document, out cause);
            Editor.Document = document;
        }
        finally
        {
            _loading = false;
        }

        UpdatePrompt();
        if (!readable)
        {
            _page?.ReportUnreadableContents(cause ?? "The stored Contents are not a document the editor accepts.");
        }
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        UpdatePrompt();
        if (_loading || _page is null)
        {
            return;
        }

        _page.MarkContentsDirty();
        _syncTimer.Stop();
        _syncTimer.Start();
    }

    // The editor lost the keyboard focus: its typing is committed as one page step, then its native undo is emptied so a later
    // visit starts with nothing to undo. Not inside a text change, so the toggle is safe (the same rule as the text boxes).
    private void OnLostKeyboardFocus(object sender, RoutedEventArgs e)
    {
        _syncTimer.Stop();
        _page?.EndTextEdit();
        ResetNativeUndo();
    }

    // A page Undo or Redo replaced the draft: the editor shows the restored Contents and its native undo must not reach back.
    private void OnDraftRestored(object? sender, EventArgs e)
    {
        _syncTimer.Stop();
        if (_page is { } page)
        {
            LoadDocument(page.Draft.Contents);
        }

        ScheduleNativeUndoReset();
    }

    private void OnSaved(object? sender, EventArgs e) => ScheduleNativeUndoReset();

    // Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z while the editor has the focus: only its own undo or redo, and nothing at all when it has
    // nothing to undo or redo. The page history never answers in that case.
    private void OnNativeUndoRequested(object? sender, EventArgs e)
    {
        if (Editor.IsKeyboardFocused && Editor.CanUndo)
        {
            Editor.Undo();
        }
    }

    private void OnNativeRedoRequested(object? sender, EventArgs e)
    {
        if (Editor.IsKeyboardFocused && Editor.CanRedo)
        {
            Editor.Redo();
        }
    }

    // Toggling IsUndoEnabled clears the undo stack. It runs from the dispatcher after the bindings have applied, and never
    // inside a text-change event (the toggle throws while a change block is open).
    private void ScheduleNativeUndoReset() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(ResetNativeUndo));

    private void ResetNativeUndo()
    {
        Editor.IsUndoEnabled = false;
        Editor.IsUndoEnabled = true;
    }

    private void UpdatePrompt() =>
        PromptHost.Visibility = ContentsCodec.IsEmpty(Editor.Document) ? Visibility.Visible : Visibility.Collapsed;
}
