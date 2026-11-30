using System.Windows.Controls;
using System.Windows.Input;

namespace Todo2026.App.Views;

public partial class ArchiveCardView : UserControl
{
    public ArchiveCardView()
    {
        InitializeComponent();
    }

    // A card TAG badge has no action: marking the left button handled keeps a click or double-click on a badge from reaching
    // the card body (Archive.OpenItem is a double-click on the card body only).
    private void OnTagsMouseLeftButtonDown(object sender, MouseButtonEventArgs e) => e.Handled = true;
}
