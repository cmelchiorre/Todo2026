using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views;

// The shared TAG suggestion popup, anchored under the input it serves. Its DataContext is a TagSuggestionsViewModel. It never takes
// the keyboard focus (see the XAML), and it is open only while the list is open AND the Target has the keyboard focus, so it
// disappears with the focus (another control, another window) and returns with it.
public partial class TagSuggestionPopup : UserControl
{
    public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
        nameof(Target),
        typeof(FrameworkElement),
        typeof(TagSuggestionPopup),
        new PropertyMetadata(null, OnTargetChanged));

    private TagSuggestionsViewModel? _model;

    public TagSuggestionPopup()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => UpdateOpen();
        Unloaded += (_, _) => ListPopup.IsOpen = false;
    }

    // The input the list serves: it supplies the anchor and the focus condition.
    public FrameworkElement? Target
    {
        get => (FrameworkElement?)GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    private static void OnTargetChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var popup = (TagSuggestionPopup)sender;
        if (e.OldValue is FrameworkElement old)
        {
            old.IsKeyboardFocusWithinChanged -= popup.OnTargetFocusChanged;
        }

        if (e.NewValue is FrameworkElement current)
        {
            current.IsKeyboardFocusWithinChanged += popup.OnTargetFocusChanged;
        }

        popup.UpdateOpen();
    }

    private void OnTargetFocusChanged(object sender, DependencyPropertyChangedEventArgs e) => UpdateOpen();

    // Follows the current view model only: the old one is unsubscribed.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_model is not null)
        {
            _model.PropertyChanged -= OnModelChanged;
        }

        _model = e.NewValue as TagSuggestionsViewModel;
        if (_model is not null)
        {
            _model.PropertyChanged += OnModelChanged;
        }

        UpdateOpen();
    }

    private void OnModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TagSuggestionsViewModel.IsOpen) or nameof(TagSuggestionsViewModel.Items))
        {
            UpdateOpen();
        }
    }

    private void UpdateOpen() => ListPopup.IsOpen = IsLoaded && _model is { IsOpen: true } && Target is { IsKeyboardFocusWithin: true };
}
