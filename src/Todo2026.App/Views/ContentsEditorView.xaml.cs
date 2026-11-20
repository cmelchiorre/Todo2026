using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Todo2026.App.Services;
using Todo2026.App.ViewModels;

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
// (IContentsEditor.Serialize): the view model never sees a WPF type.
public partial class ContentsEditorView : UserControl, IContentsEditor
{
    private ItemPageViewModel? _page;

    // True while the document is being replaced from the draft: the TextChanged of the load is not an edit of the USER.
    private bool _loading;

    public ContentsEditorView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as ItemPageViewModel);
        Editor.TextChanged += OnTextChanged;
    }

    public string Serialize() => ContentsCodec.Serialize(Editor.Document);

    // The debounce tick, public so tests can run it without waiting.
    public void RunSyncTick() => _ = _page;

    private void Attach(ItemPageViewModel? page)
    {
        if (ReferenceEquals(page, _page))
        {
            return;
        }

        Detach();
        if (page is null)
        {
            return;
        }

        _page = page;
        page.AttachContentsEditor(this);
        LoadDocument(page.Draft.Contents);
    }

    private void Detach()
    {
        _page?.AttachContentsEditor(null);
        _page = null;
    }

    // Replaces the document by the stored string. Nothing in it is an edit of the USER, so the dirty flag stays as it is.
    private void LoadDocument(string xaml)
    {
        _loading = true;
        try
        {
            Editor.Document = ContentsCodec.Load(xaml);
        }
        finally
        {
            _loading = false;
        }

        UpdatePrompt();
    }

    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        UpdatePrompt();
        if (!_loading)
        {
            _page?.MarkContentsDirty();
        }
    }

    private void UpdatePrompt() =>
        PromptHost.Visibility = ContentsCodec.IsEmpty(Editor.Document) ? Visibility.Visible : Visibility.Collapsed;
}
