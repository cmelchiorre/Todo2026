using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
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
    private static readonly TimeSpan SyncDelay = TimeSpan.FromMilliseconds(1000);

    private readonly DispatcherTimer _syncTimer = new() { Interval = SyncDelay };
    private readonly List<KeyBinding> _linkBindings = [];
    private ItemPageViewModel? _page;

    // True while the document is being replaced from the draft: the TextChanged of the load is not an edit of the USER.
    private bool _loading;

    // True when the editor lost the keyboard focus while a dialog was open: the focus that comes back is a return, not an entry.
    private bool _leftForADialog;

    // True while a toolbar action gives the keyboard focus back to the editor: that is a return (the selection stays), not an entry.
    private bool _toolbarReturnsTheFocus;

    // Ctrl+T on the editor itself (assumption A2): see Attach.
    private KeyBinding? _titleBinding;

    // The list keys on the editor itself (Ctrl+Shift+L / N, Tab, Shift+Tab): see Attach.
    private readonly List<KeyBinding> _listBindings = [];
    private readonly List<CommandBinding> _listCommandBindings = [];

    // The tip of an embedded link (D-03, D-25) and the rest delay that opens it: see RefreshLinkTip.
    private const string CtrlClickTip = "Ctrl+Click to open";
    private readonly ToolTip _linkTip;
    private readonly DispatcherTimer _linkTipTimer;

    // The window whose Ctrl keys and deactivation the link pointer follows (see HookWindow).
    private Window? _window;

    // The two color buttons open their palette from their own mouse press and release (see OnColorButtonPreviewMouseLeftButtonDown);
    // the toggle owns the rule "a click on the open control closes it".
    private readonly PopupAnchorToggle _textColorToggle;
    private readonly PopupAnchorToggle _backgroundToggle;

    // The color button the mouse was pressed on and not yet released or left.
    private object? _pressedColorButton;

    // The position of the highlight in the palette that is open (index 0 is the "Default" / "None" choice).
    private int _highlight;

    // The highlighted choice of an open color palette (D-29): the palette keeps the keyboard focus where it was, so the choice
    // that Enter would apply is marked by this flag instead, and Style.Swatch / Style.Swatch.Label draw the ring for it.
    public static readonly DependencyProperty IsHighlightedProperty = DependencyProperty.RegisterAttached(
        "IsHighlighted", typeof(bool), typeof(ContentsEditorView), new PropertyMetadata(false));

    public static bool GetIsHighlighted(DependencyObject element) => (bool)element.GetValue(IsHighlightedProperty);

    public static void SetIsHighlighted(DependencyObject element, bool value) => element.SetValue(IsHighlightedProperty, value);

    // What follows the text inside the scroll area (the Links control of the ITEM PAGE).
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(
        nameof(Footer), typeof(object), typeof(ContentsEditorView));

    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public ContentsEditorView()
    {
        InitializeComponent();
        Scroller.PreviewMouseWheel += OnScrollerPreviewMouseWheel;
        Editor.SelectionChanged += (_, _) => ScheduleCaretIntoView();
        DataContextChanged += (_, _) => Attach(DataContext as ItemPageViewModel);
        Loaded += (_, _) => Attach(DataContext as ItemPageViewModel);
        Unloaded += (_, _) => Release();
        _syncTimer.Tick += (_, _) => RunSyncTick();

        Editor.TextChanged += OnTextChanged;
        Editor.SelectionChanged += (_, _) => RefreshToggles();
        _textColorToggle = new PopupAnchorToggle(TextColorPopup, TextColorButton);
        _backgroundToggle = new PopupAnchorToggle(BackgroundPopup, BackgroundButton);

        // D-29: the color buttons are Tab stops, but a mouse press on them must leave the keyboard focus (and the selection) in the
        // editor, so the press never reaches the button's own focus handling and the view completes the click itself.
        foreach (var button in new[] { TextColorButton, BackgroundButton })
        {
            button.PreviewMouseLeftButtonDown += OnColorButtonPreviewMouseLeftButtonDown;
            button.PreviewMouseLeftButtonUp += OnColorButtonPreviewMouseLeftButtonUp;
            button.MouseLeave += (_, _) => _pressedColorButton = null;
        }
        TextColorPopup.Opened += (_, _) => OnPaletteOpened(TextColorPopup);
        BackgroundPopup.Opened += (_, _) => OnPaletteOpened(BackgroundPopup);
        TextColorPopup.Closed += (_, _) => ClearHighlight(TextColorPopup);
        BackgroundPopup.Closed += (_, _) => ClearHighlight(BackgroundPopup);
        DataObject.AddPastingHandler(Editor, (_, e) => FilterToPlainText(e));

        // D-04: all the typing and formatting of one focus visit is one page-history step; native undo never reaches back
        // across a visit.
        Editor.GotKeyboardFocus += OnEditorGotKeyboardFocus;
        Editor.LostKeyboardFocus += OnLostKeyboardFocus;

        // D-03: Ctrl+Click on an embedded link opens it (a plain click when read-only); see OnEditorPreviewMouseLeftButtonDown.
        // D-25: the hand cursor and the tip over a link, and every way they are taken away again (Pitfall 7).
        Editor.PreviewMouseLeftButtonDown += OnEditorPreviewMouseLeftButtonDown;
        _linkTip = new ToolTip { Content = CtrlClickTip, PlacementTarget = Editor, Placement = PlacementMode.Mouse };
        _linkTipTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ToolTipService.GetInitialShowDelay(Editor)) };
        _linkTipTimer.Tick += (_, _) => RunLinkTipTick();
        Editor.PreviewMouseMove += OnEditorPreviewMouseMove;
        Editor.PreviewMouseDown += (_, _) => CloseLinkTip();
        Editor.MouseLeave += (_, _) => ResetLinkPointer();
        Loaded += (_, _) => HookWindow(Window.GetWindow(this));
        Unloaded += (_, _) =>
        {
            ResetLinkPointer();
            HookWindow(null);
        };
    }

    // ----- The scroll area -----

    // The editor and the Links list have scroll viewers of their own that would swallow the wheel even with nothing to scroll.
    // The wheel scrolls this area, unless an inner viewer under the pointer can still move that way.
    private void OnScrollerPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        for (var node = e.OriginalSource as DependencyObject;
             node is not null && !ReferenceEquals(node, Scroller);
             node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
        {
            if (node is ScrollViewer inner
                && (e.Delta > 0 ? inner.VerticalOffset > 0 : inner.VerticalOffset < inner.ScrollableHeight))
            {
                return;
            }
        }

        // 48 DIPs per wheel notch, as a ScrollViewer does.
        Scroller.ScrollToVerticalOffset(Scroller.VerticalOffset - (e.Delta * 48.0 / Mouse.MouseWheelDeltaForOneLine));
        e.Handled = true;
    }

    // Ctrl+End (with Shift too), wherever the focus is on the page, ends the whole scroll area, so the footer is fully in sight.
    // The key stays with the focused control (the editor or a field moves its caret); the scroll runs at a lower priority than
    // the caret following, so it has the last word. Nothing scrolls behind a dialog.
    private void ScrollToEndOnCtrlEnd(KeyEventArgs e)
    {
        if (!e.Handled && e.Key == Key.End && (Keyboard.Modifiers & ModifierKeys.Control) != 0 && _page is { IsDialogOpen: false })
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(Scroller.ScrollToEnd));
        }
    }

    // Deferred until the layout has followed the change that moved the caret.
    private void ScheduleCaretIntoView() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(BringCaretIntoView));

    private void BringCaretIntoView()
    {
        if (!Editor.IsKeyboardFocused)
        {
            return;
        }

        var caret = Editor.CaretPosition.GetCharacterRect(LogicalDirection.Forward);
        if (caret.IsEmpty)
        {
            return;
        }

        var top = Editor.TranslatePoint(caret.TopLeft, Scroller).Y;
        var bottom = top + caret.Height;
        if (top < 0)
        {
            Scroller.ScrollToVerticalOffset(Scroller.VerticalOffset + top);
        }
        else if (bottom > Scroller.ViewportHeight)
        {
            Scroller.ScrollToVerticalOffset(Scroller.VerticalOffset + bottom - Scroller.ViewportHeight);
        }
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

    // ----- Opening an embedded link (EditItem.OpenLink, Open LINK; ITEM-18, D-03, D-25) -----

    // The link a click at the point would open, or null. D-03: in the editable Contents only a Ctrl+Click opens (a plain click is
    // the editor's own and places the caret, so a caption can still be edited); with the editor read-only a plain click opens.
    // Nothing opens without a page or behind an open dialog.
    private Hyperlink? LinkToOpenAt(Point point, ModifierKeys modifiers)
    {
        if (_page is not { } page || page.IsDialogOpen)
        {
            return null;
        }

        if (!Editor.IsReadOnly && (modifiers & ModifierKeys.Control) == 0)
        {
            return null;
        }

        return ContentsLinks.LinkAt(Editor, point);
    }

    // A click at the point (editor coordinates) with the modifiers held: when it is an open gesture on an embedded link, the
    // link's stored target (NavigateUri.OriginalString, spaces and '#' as typed) goes to the page's OpenLinkCommand, and the shared
    // opener checks and launches it. True means the click was the open gesture and is consumed. Public so the tests drive it
    // with constructed points and modifiers instead of the real mouse.
    public bool TryOpenLinkAt(Point point, ModifierKeys modifiers)
    {
        if (LinkToOpenAt(point, modifiers) is not { } link || _page is not { } page)
        {
            return false;
        }

        var target = ContentsLinks.TargetOf(link);
        if (page.OpenLinkCommand.CanExecute(target))
        {
            page.OpenLinkCommand.Execute(target);
        }

        // An open still running (the command is busy) makes this click do nothing; it is still the open gesture, never a caret move.
        return true;
    }

    // D-25: the pointer shows what a click would do. Over an embedded link with Ctrl held (or with the editor read-only, where a
    // plain click opens) it is the hand; everywhere else the I-beam, assigned explicitly (assumption A7). The cursor lives on the
    // editor, never on the Hyperlink: a Cursor written there is ignored by the editor and would be serialized into the stored
    // Contents, which the D-15 allowlist refuses (T-5-17). Public so the tests drive it with constructed points and modifiers.
    public void RefreshLinkPointer(Point point, ModifierKeys modifiers) =>
        SetEditorCursor(LinkToOpenAt(point, modifiers) is not null ? Cursors.Hand : Cursors.IBeam);

    // D-03, D-25: resting on an embedded link of the editable Contents shows the Ctrl+Click tip. The framework tooltip does not
    // work here: a link is not an element of its own for hit testing (IsDocumentEnabled stays False), and a ToolTip assigned to
    // the editor while the pointer is already over it never opened (05-05 probe with a real pointer at rest; research Pattern 6
    // saw the same). So the view owns a ToolTip at the pointer: every move over a link restarts the rest delay (the system's
    // initial tooltip delay), the tick opens it, and leaving the link, a key, a mouse button, MouseLeave, the loss of the focus or
    // of the window close it. No tip while read-only (a plain click opens then) or behind a dialog. Public for the tests.
    public void RefreshLinkTip(Point point)
    {
        if (LinkTipApplies() && ContentsLinks.LinkAt(Editor, point) is not null)
        {
            if (!_linkTip.IsOpen)
            {
                _linkTipTimer.Stop();
                _linkTipTimer.Start();
            }

            return;
        }

        CloseLinkTip();
    }

    // The rest delay has passed over a link; public so a test can run it without waiting for the timer.
    public void RunLinkTipTick()
    {
        var resting = _linkTipTimer.IsEnabled;
        _linkTipTimer.Stop();
        if (resting && LinkTipApplies())
        {
            _linkTip.IsOpen = true;
        }
    }

    public bool IsLinkTipOpen => _linkTip.IsOpen;

    public string LinkTipText => _linkTip.Content as string ?? "";

    private bool LinkTipApplies() => _page is { IsDialogOpen: false } && !Editor.IsReadOnly;

    private void CloseLinkTip()
    {
        _linkTipTimer.Stop();
        if (_linkTip.IsOpen)
        {
            _linkTip.IsOpen = false;
        }
    }

    // Pitfall 7: neither the hand nor the tip outlives the gesture (the pointer left, the focus or the window went away).
    private void ResetLinkPointer()
    {
        SetEditorCursor(Cursors.IBeam);
        CloseLinkTip();
    }

    private void SetEditorCursor(Cursor cursor)
    {
        if (ReferenceEquals(Editor.Cursor, cursor))
        {
            return;
        }

        Editor.Cursor = cursor;
        Mouse.UpdateCursor();
    }

    private void OnEditorPreviewMouseMove(object sender, MouseEventArgs e)
    {
        var point = e.GetPosition(Editor);
        RefreshLinkPointer(point, Keyboard.Modifiers);
        if (e.LeftButton == MouseButtonState.Pressed || e.RightButton == MouseButtonState.Pressed)
        {
            CloseLinkTip();
        }
        else
        {
            RefreshLinkTip(point);
        }
    }

    // The window sees Ctrl go down or up wherever the focus is (the tunnel runs before the editor), so pressing or releasing Ctrl
    // while the pointer rests on a link changes the cursor at once (research Pattern 6). Any key closes the tip.
    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        CloseLinkTip();
        if (e.Key is Key.LeftCtrl or Key.RightCtrl)
        {
            RefreshLinkPointerAtMouse(Keyboard.Modifiers | ModifierKeys.Control);
        }

        HandlePaletteKey(e);
        ScrollToEndOnCtrlEnd(e);
    }

    private void OnWindowPreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftCtrl or Key.RightCtrl)
        {
            var otherCtrl = e.Key == Key.LeftCtrl ? Key.RightCtrl : Key.LeftCtrl;
            RefreshLinkPointerAtMouse(Keyboard.IsKeyDown(otherCtrl)
                ? Keyboard.Modifiers | ModifierKeys.Control
                : Keyboard.Modifiers & ~ModifierKeys.Control);
        }
    }

    private void RefreshLinkPointerAtMouse(ModifierKeys modifiers)
    {
        if (Editor.IsMouseOver)
        {
            RefreshLinkPointer(Mouse.GetPosition(Editor), modifiers);
        }
        else
        {
            SetEditorCursor(Cursors.IBeam);
        }
    }

    // The window of the editor: its Ctrl keys and its deactivation. Hooked while the view is loaded.
    private void HookWindow(Window? window)
    {
        if (ReferenceEquals(window, _window))
        {
            return;
        }

        if (_window is { } previous)
        {
            previous.PreviewKeyDown -= OnWindowPreviewKeyDown;
            previous.PreviewKeyUp -= OnWindowPreviewKeyUp;
            previous.Deactivated -= OnWindowDeactivated;
        }

        _window = window;
        if (window is not null)
        {
            window.PreviewKeyDown += OnWindowPreviewKeyDown;
            window.PreviewKeyUp += OnWindowPreviewKeyUp;
            window.Deactivated += OnWindowDeactivated;
        }
    }

    private void OnWindowDeactivated(object? sender, EventArgs e) => ResetLinkPointer();

    // D-03, D-25: the click is examined before the editor sees it. A Ctrl+Click on a link (a plain click when read-only) is
    // handled here, so the editor never moves the caret, changes the selection or takes the focus for it (research Pattern 6:
    // the caret stayed 64 -> 64). Every other click, a plain click on a link included, goes on to the editor unchanged. The
    // second click of a double click on a link is consumed too, but opens nothing more.
    private void OnEditorPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        var point = e.GetPosition(Editor);
        var modifiers = Keyboard.Modifiers;
        e.Handled = e.ClickCount > 1
            ? LinkToOpenAt(point, modifiers) is not null
            : TryOpenLinkAt(point, modifiers);
    }

    // ----- The keyboard map of the ITEM PAGE column (ITEM-23, ui-ux-specs 2.4 Rules) -----

    // True when the keyboard event came from the editor itself (the page's Up/Down map asks, because the editor is its own focus target).
    public bool IsEditor(object? source) => ReferenceEquals(source, Editor);

    public void FocusEditor() => Editor.Focus();

    // The caret is on the first visual line of the document: no line above it. A selection is not a caret, so Up and Down keep
    // their editor meaning for it. GetLineStartPosition reports how many lines it moved (0: there is none in that direction); it
    // needs the layout, which is brought up to date first.
    public bool IsCaretOnFirstLine() => HasEmptySelection() && !HasLine(-1);

    // The caret is on the last visual line of the document: no line below it.
    public bool IsCaretOnLastLine() => HasEmptySelection() && !HasLine(1);

    private bool HasEmptySelection() => Editor.Selection.IsEmpty;

    private bool HasLine(int direction)
    {
        if (!Editor.IsArrangeValid)
        {
            Editor.UpdateLayout();
        }

        Editor.CaretPosition.GetLineStartPosition(direction, out var moved);
        return moved != 0;
    }

    // P4-04: the caret goes to the start of the Contents only when the focus comes by keyboard from another element of the page.
    // A click places the caret where clicked, focus returning from a dialog keeps the caret where it was (Ctrl+K), and so does a
    // window that is activated again (the focus then has no previous element).
    public static bool ShouldMoveCaretToStart(bool leftButtonPressed, bool cameFromDialog, bool cameFromAnotherElement) =>
        !leftButtonPressed && !cameFromDialog && cameFromAnotherElement;

    private void OnEditorGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        _page?.BeginTextEdit(ItemTextField.Contents);

        var cameFromDialog = _leftForADialog;
        _leftForADialog = false;

        // A Tab from a color button of the toolbar is an entry from another element of the page (D-29); the return of a toolbar
        // action is not.
        var cameFromAnotherElement = !_toolbarReturnsTheFocus
            && e.OldFocus is DependencyObject previous
            && !ReferenceEquals(previous, Editor)
            && (!IsAncestorOf(previous) || ReferenceEquals(previous, TextColorButton) || ReferenceEquals(previous, BackgroundButton));
        if (ShouldMoveCaretToStart(Mouse.LeftButton == MouseButtonState.Pressed, cameFromDialog, cameFromAnotherElement))
        {
            Editor.CaretPosition = Editor.Document.ContentStart;
        }
    }

    // ----- The formatting toolbar (P4-07, D-OPEN-3) -----

    // One of the three toggles changed. The change is either the USER's (a click, Space, UI Automation) or the refresh that sets the
    // button from the selection; the refresh never differs from the selection, so only a real change runs the editor's own command.
    private void OnFormatToggled(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton button)
        {
            return;
        }

        var (command, current) =
            ReferenceEquals(button, BoldToggle) ? (EditingCommands.ToggleBold, IsBold())
            : ReferenceEquals(button, ItalicToggle) ? (EditingCommands.ToggleItalic, IsItalic())
            : (EditingCommands.ToggleUnderline, IsUnderlined());
        if (button.IsChecked == current)
        {
            return;
        }

        command.Execute(null, Editor);
        KeepTheEditorFocused();
        RefreshToggles();
    }

    private void OnTextColorChosen(object sender, RoutedEventArgs e) =>
        ApplyChosenColor(e, TextElement.ForegroundProperty, TextColorPopup);

    private void OnBackgroundChosen(object sender, RoutedEventArgs e) =>
        ApplyChosenColor(e, TextElement.BackgroundProperty, BackgroundPopup);

    // A swatch was checked (a click, Space, UI Automation): its color goes to the selection with a frozen brush and the popup
    // closes. The default entry takes the local value away instead of writing one: the text then follows the editor's own color
    // and the stored document stays free of it. The swatch is unchecked again, so the same choice can be made twice.
    private void ApplyChosenColor(RoutedEventArgs e, DependencyProperty property, Popup popup)
    {
        if (e.OriginalSource is not RadioButton { IsChecked: true, DataContext: ContentsColor color } swatch)
        {
            return;
        }

        ApplyColor(color, property);
        swatch.IsChecked = false;

        // Closing inside the click that chose would swallow the rest of it (the same rule as the Priority popup).
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => popup.IsOpen = false);
    }

    // The color goes to the selection (one code path for the mouse and the keyboard choice) and the editor takes the keyboard
    // focus back, keeping that selection.
    private void ApplyColor(ContentsColor color, DependencyProperty property)
    {
        if (color.IsDefault)
        {
            ClearColor(property);
        }
        else
        {
            Editor.Selection.ApplyPropertyValue(property, color.Brush);
        }

        KeepTheEditorFocused();
    }

    // ----- The keyboard path of the color palettes (D-29, UI-07) -----

    // The palette that is open, or null. Only one can be: a press outside the open popup closes it.
    private Popup? OpenPalette() => TextColorPopup.IsOpen ? TextColorPopup : BackgroundPopup.IsOpen ? BackgroundPopup : null;

    private IReadOnlyList<ContentsColor> ColorsOf(Popup popup) =>
        ReferenceEquals(popup, TextColorPopup) ? ContentsPalette.TextColors : ContentsPalette.BackgroundColors;

    private DependencyProperty PropertyOf(Popup popup) =>
        ReferenceEquals(popup, TextColorPopup) ? TextElement.ForegroundProperty : TextElement.BackgroundProperty;

    // A mouse click on a color button opens (or closes) its palette without the button taking the keyboard focus. The press is
    // only remembered: a StaysOpen=false popup opened while the mouse button is still held does not survive the release.
    private void OnColorButtonPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _pressedColorButton = sender;
        e.Handled = true;
    }

    // Not deferred: the toggle must run before PopupAnchorToggle's queued reset of "ignore the click that closed the popup".
    private void OnColorButtonPreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!ReferenceEquals(sender, _pressedColorButton))
        {
            return;
        }

        _pressedColorButton = null;
        (ReferenceEquals(sender, TextColorButton) ? _textColorToggle : _backgroundToggle).OnAnchorClick();
    }

    // Routed from the window, before any control: while a palette is open its keys belong to it and never reach the document or
    // the page (T-06-51). Space or Enter on a focused color button opens its palette.
    private void HandlePaletteKey(KeyEventArgs e)
    {
        var plain = Keyboard.Modifiers == ModifierKeys.None;
        if (OpenPalette() is not { } palette)
        {
            if (plain && e.Key is Key.Space or Key.Enter && (ReferenceEquals(e.OriginalSource, TextColorButton) || ReferenceEquals(e.OriginalSource, BackgroundButton)))
            {
                (ReferenceEquals(e.OriginalSource, TextColorButton) ? TextColorPopup : BackgroundPopup).IsOpen = true;
                e.Handled = true;
            }

            return;
        }

        switch (e.Key)
        {
            case Key.Left or Key.Up when plain:
                MovePaletteHighlight(-1);
                e.Handled = true;
                break;
            case Key.Right or Key.Down when plain:
                MovePaletteHighlight(1);
                e.Handled = true;
                break;
            case Key.Enter or Key.Space when plain:
                ApplyColor(ColorsOf(palette)[_highlight], PropertyOf(palette));
                palette.IsOpen = false;
                e.Handled = true;
                break;
            case Key.Escape when plain:
                // The first Esc only closes the palette: handled, so the ITEM PAGE stays open.
                palette.IsOpen = false;
                e.Handled = true;
                break;
            case Key.Tab:
                // Closes without a change and lets the focus move as usual.
                palette.IsOpen = false;
                break;
        }
    }

    // The palette opened (by the mouse or the keyboard): the highlight starts on the color of the selection.
    private void OnPaletteOpened(Popup palette)
    {
        _highlight = IndexOfSelectionColor(palette);
        ShowHighlight(palette);
    }

    // The swatch whose color the whole selection has; "Default" / "None" when it has none or several (a mixed selection has no
    // single value).
    private int IndexOfSelectionColor(Popup palette)
    {
        var colors = ColorsOf(palette);
        if (Editor.Selection.GetPropertyValue(PropertyOf(palette)) is SolidColorBrush { Color: var current })
        {
            for (var i = 1; i < colors.Count; i++)
            {
                if (colors[i].Brush.Color == current)
                {
                    return i;
                }
            }
        }

        return 0;
    }

    // Left and Up go back, Right and Down go on, wrapping around; the "Default" / "None" choice comes first.
    private void MovePaletteHighlight(int step)
    {
        if (OpenPalette() is not { } palette)
        {
            return;
        }

        var count = ColorsOf(palette).Count;
        _highlight = (((_highlight + step) % count) + count) % count;
        ShowHighlight(palette);
    }

    private void ShowHighlight(Popup palette)
    {
        if (palette.Child is not { } content)
        {
            return;
        }

        // The swatches are generated by the layout of the opened popup.
        content.UpdateLayout();
        var highlighted = ColorsOf(palette)[_highlight];
        foreach (var radio in ChoicesOf(content))
        {
            SetIsHighlighted(radio, radio.DataContext is ContentsColor color && color == highlighted);
        }
    }

    private static void ClearHighlight(Popup palette)
    {
        if (palette.Child is { } content)
        {
            foreach (var radio in ChoicesOf(content))
            {
                SetIsHighlighted(radio, false);
            }
        }
    }

    // The choices of a palette in document order: the "Default" / "None" label, then the swatches.
    private static IEnumerable<RadioButton> ChoicesOf(DependencyObject node)
    {
        if (node is RadioButton radio)
        {
            yield return radio;
        }

        if (node is not Visual)
        {
            yield break;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            foreach (var found in ChoicesOf(VisualTreeHelper.GetChild(node, i)))
            {
                yield return found;
            }
        }
    }

    // A brush that no Run keeps: it marks the Runs the selection was split into, so their local value can be taken away again.
    private static readonly Brush ClearMarker = CreateClearMarker();

    private static SolidColorBrush CreateClearMarker()
    {
        var brush = new SolidColorBrush(Colors.Transparent);
        brush.Freeze();
        return brush;
    }

    // TextRange.ApplyPropertyValue refuses DependencyProperty.UnsetValue, so "take the local color away" is done in two moves in
    // one change block: the selection is marked with ClearMarker (which makes WPF split the Runs at its edges), and then the
    // local value of every element that carries that very brush is cleared. The text follows the editor's own color again, or
    // has no background, and the stored document gets no attribute for it.
    private void ClearColor(DependencyProperty property)
    {
        Editor.BeginChange();
        try
        {
            Editor.Selection.ApplyPropertyValue(property, ClearMarker);
            ClearMarked(Editor.Document, property);
        }
        finally
        {
            Editor.EndChange();
        }
    }

    private static void ClearMarked(object node, DependencyProperty property)
    {
        if (node is TextElement element && ReferenceEquals(element.ReadLocalValue(property), ClearMarker))
        {
            element.ClearValue(property);
        }

        if (node is DependencyObject parent)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(parent))
            {
                ClearMarked(child, property);
            }
        }
    }

    // The toolbar acts on the editor: when the selection was made while another field had the focus, the formatting still lands in
    // the editor, which then takes the focus back so the change is part of its "Edit contents" visit and not a step without one.
    private void KeepTheEditorFocused()
    {
        if (Editor.IsKeyboardFocused)
        {
            return;
        }

        _toolbarReturnsTheFocus = true;
        try
        {
            Editor.Focus();
        }
        finally
        {
            _toolbarReturnsTheFocus = false;
        }
    }

    private bool IsBold() => Editor.Selection.GetPropertyValue(TextElement.FontWeightProperty) is FontWeight weight && weight == FontWeights.Bold;

    private bool IsItalic() => Editor.Selection.GetPropertyValue(TextElement.FontStyleProperty) is FontStyle style && style == FontStyles.Italic;

    private bool IsUnderlined() =>
        Editor.Selection.GetPropertyValue(Inline.TextDecorationsProperty) is TextDecorationCollection decorations
        && decorations.Any(decoration => decoration.Location == TextDecorationLocation.Underline);

    // The toggles show the format of the selection (or of the caret): refreshed on a selection change and on every change of the
    // document, because a shortcut such as Ctrl+B changes a format without moving the selection.
    private void RefreshToggles()
    {
        BoldToggle.IsChecked = IsBold();
        ItalicToggle.IsChecked = IsItalic();
        UnderlineToggle.IsChecked = IsUnderlined();
        var kind = Editor.Selection.Start.Paragraph is { } line ? ContentsLists.KindOf(line) : ContentsListKind.None;
        BulletedToggle.IsChecked = kind == ContentsListKind.Bulleted;
        NumberedToggle.IsChecked = kind == ContentsListKind.Numbered;
    }

    // ----- Lists (EditItem.EditContent:BulletedList / NumberedList / IndentListItem / OutdentListItem) -----

    // A routed command, not a plain ICommand: WPF marks the key handled for an ICommand even when it cannot execute, which would
    // keep Tab from moving the focus off a normal line. A routed command can let the key go on (ContinueRouting).
    private void AddListBinding(ActionDefinition action, Action run, Func<bool> canRun)
    {
        var command = new RoutedCommand(action.Id, typeof(ContentsEditorView));
        var commandBinding = new CommandBinding(
            command,
            (_, e) => run(),
            (_, e) =>
            {
                e.CanExecute = canRun();
                e.ContinueRouting = !e.CanExecute;
            });
        Editor.CommandBindings.Add(commandBinding);
        _listCommandBindings.Add(commandBinding);
        foreach (var binding in ActionKeyBindings.CreateScoped(action, command))
        {
            Editor.InputBindings.Add(binding);
            _listBindings.Add(binding);
        }
    }

    private bool OnListLine() => !Editor.IsReadOnly && ContentsLists.HasListLine(Editor.Selection);

    private void ToggleList(ContentsListKind kind) => ChangeList(editor => ContentsLists.Toggle(editor, kind));

    private void ChangeList(Func<RichTextBox, bool> change)
    {
        KeepTheEditorFocused();
        change(Editor);
        RefreshToggles();
    }

    // A click, Space or UI Automation changed one of the two toggles, or the refresh set it from the caret line. The refresh never
    // differs from the caret line, so only a real change runs the command (the rule of OnFormatToggled).
    private void OnListToggled(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton button)
        {
            return;
        }

        var kind = ReferenceEquals(button, BulletedToggle) ? ContentsListKind.Bulleted : ContentsListKind.Numbered;
        var current = Editor.Selection.Start.Paragraph is { } line && ContentsLists.KindOf(line) == kind;
        if (button.IsChecked != current)
        {
            ToggleList(kind);
        }
    }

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

        // Ctrl+T (EditItem.EditTitle) from inside the editor. The editor has a Ctrl+T of its own, EditingCommands.IncreaseIndentation,
        // registered as a class binding, which indents a list item and consumes the key. An instance binding on the editor is
        // looked at before any class binding, so the registry's own gesture always reaches the Title, in a list too. It is made from
        // the registry row (DC-10); the command is the one the window runs for the same row.
        var focusTitle = new RelayCommand(page.FocusTitle);
        _titleBinding = ActionKeyBindings.CreateScoped(ActionRegistry.EditItemEditTitle, focusTitle)[0];
        Editor.InputBindings.Add(_titleBinding);

        // The list keys (ui-ux-specs 2.4, "Lists in Contents"), from the registry rows. Instance bindings, so they come before the
        // editor's own class bindings: Ctrl+Shift+L / N would switch the whole list, Tab would leave the editor. Tab and Shift+Tab
        // only apply on a list line (CanExecute); on any other line they are not handled and the focus moves as before.
        AddListBinding(ActionRegistry.EditItemBulletedList, () => ToggleList(ContentsListKind.Bulleted), () => !Editor.IsReadOnly);
        AddListBinding(ActionRegistry.EditItemNumberedList, () => ToggleList(ContentsListKind.Numbered), () => !Editor.IsReadOnly);
        AddListBinding(ActionRegistry.EditItemIndentListItem, () => ChangeList(ContentsLists.Indent), OnListLine);
        AddListBinding(ActionRegistry.EditItemOutdentListItem, () => ChangeList(ContentsLists.Outdent), OnListLine);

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
        TextColorPopup.IsOpen = false;
        BackgroundPopup.IsOpen = false;
        CloseLinkTip();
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
        if (_titleBinding is not null)
        {
            Editor.InputBindings.Remove(_titleBinding);
            _titleBinding = null;
        }

        foreach (var binding in _listBindings)
        {
            Editor.InputBindings.Remove(binding);
        }

        _listBindings.Clear();
        foreach (var binding in _listCommandBindings)
        {
            Editor.CommandBindings.Remove(binding);
        }

        _listCommandBindings.Clear();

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
        RefreshToggles();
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
        _leftForADialog = _page?.IsDialogOpen == true;
        ResetLinkPointer();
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
