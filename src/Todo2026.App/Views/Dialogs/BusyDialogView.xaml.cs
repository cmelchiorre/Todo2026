using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Todo2026.App.Views.Dialogs;

// The busy dialog has no control to focus and binds no key: Esc does nothing (Pitfall 13). Focus moves into the panel so no
// control behind the scrim keeps the keyboard while the work runs.
public partial class BusyDialogView : UserControl
{
    public BusyDialogView()
    {
        InitializeComponent();
        // Focusable for the programmatic focus only: never a Tab stop (ui-ux-specs 1.10) and no focus rectangle.
        Focusable = true;
        IsTabStop = false;
        FocusVisualStyle = null;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => Focus());
}
