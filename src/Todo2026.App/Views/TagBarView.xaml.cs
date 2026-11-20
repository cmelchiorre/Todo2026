using System.Windows.Controls;
using System.Windows.Input;
using Todo2026.App.ViewModels;

namespace Todo2026.App.Views;

// The tag bar of the ITEM PAGE (Add TAG to ITEM). The entry takes "#name" and ends the name with Space, Tab or Enter.
public partial class TagBarView : UserControl
{
    public TagBarView()
    {
        InitializeComponent();
        TagEntry.PreviewKeyDown += OnEntryPreviewKeyDown;
    }

    // A space never enters a name: it ends it (Add TAG 3).
    private void OnEntryPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space && DataContext is ItemPageViewModel page)
        {
            page.CommitTagEntry();
            e.Handled = true;
        }
    }
}
