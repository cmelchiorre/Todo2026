using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Todo2026.App.Views.Dialogs;

public partial class CaptureItemDialogView : UserControl
{
    public CaptureItemDialogView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    // The template is applied after the content is assigned, so focus waits for input priority (D-09: the Title has initial focus).
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => TitleBox.Focus());
}
