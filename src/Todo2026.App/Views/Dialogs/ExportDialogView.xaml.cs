using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.Input;
using Todo2026.App.Services.Export;
using Todo2026.App.ViewModels.Dialogs;

namespace Todo2026.App.Views.Dialogs;

// The export dialog (D-20). Its keys belong to this view and need no Action Registry row (ui-ux-specs 2.1 Rules).
public partial class ExportDialogView : UserControl
{
    public ExportDialogView()
    {
        InitializeComponent();
        // Focusable for the programmatic focus of the busy state only (every control is disabled then): never a Tab stop
        // (ui-ux-specs 1.10) and no focus rectangle, as the busy dialog of a Data Path move.
        Focusable = true;
        IsTabStop = false;
        FocusVisualStyle = null;
        _ = new PopupAnchorToggle(FromPopup, FromButton);
        _ = new PopupAnchorToggle(ToPopup, ToButton);
        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
        PreviewKeyDown += OnPreviewKeyDown;
        KeyDown += OnKeyDown;
        FormatGroup.PreviewKeyDown += OnFormatPreviewKeyDown;
    }

    // The arrow keys switch the format (a pointer-free path, §1.10) and the focus follows the chosen radio button, the group's
    // only Tab stop. With two choices every arrow goes to the other one; the keys never leave the group.
    private void OnFormatPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not ExportDialogViewModel { IsBusy: false } dialog
            || e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down))
        {
            return;
        }

        e.Handled = true;
        dialog.Format = dialog.IsJson ? ArchiveExportFormat.Docx : ArchiveExportFormat.Json;
        (dialog.IsDocx ? DocxOption : JsonOption).Focus();
    }

    // D-20: Enter confirms while Export is enabled, except on a focused button, which runs its own action (Cancel, Export, or a
    // date field opening its calendar), and inside an open calendar, where Enter picks the day (DateSelectorView). A radio button
    // of the format and the delete check box are not such buttons: Enter on them confirms (Space toggles the check box). While
    // Export is disabled the key is swallowed and the dialog stays.
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // D-22: while the file is written Esc and Enter do nothing, and nothing behind the dialog sees them.
        if (DataContext is ExportDialogViewModel { IsBusy: true })
        {
            if (e.Key is Key.Enter or Key.Escape)
            {
                e.Handled = true;
            }

            return;
        }

        if (e.Key != Key.Enter || Keyboard.Modifiers != ModifierKeys.None || DataContext is not ExportDialogViewModel dialog)
        {
            return;
        }

        if (FromPopup.IsOpen || ToPopup.IsOpen || (e.OriginalSource is ButtonBase and not (RadioButton or CheckBox)))
        {
            return;
        }

        e.Handled = true;
        if (dialog.ConfirmCommand.CanExecute(null))
        {
            dialog.ConfirmCommand.Execute(null);
        }
    }

    // The initial focus is on Export, the primary action, when the pre-filled range can be exported; otherwise on From. In the
    // busy state every control is disabled: the panel itself takes the focus, so no control behind the scrim keeps the keyboard.
    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, FocusInitial);

    private void FocusInitial()
    {
        if (DataContext is ExportDialogViewModel { IsBusy: true })
        {
            Focus();
            return;
        }

        if (!(ExportButton.IsEnabled && ExportButton.Focus()))
        {
            FromButton.Focus();
        }
    }

    // A picked day closes its popup; PopupKeyboard then gives the focus back to the date field.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        FromPopup.IsOpen = false;
        ToPopup.IsOpen = false;
        if (e.NewValue is not ExportDialogViewModel dialog)
        {
            FromSelector.PickCommand = null;
            ToSelector.PickCommand = null;
            return;
        }

        FromSelector.PickCommand = Closing(dialog.PickFromCommand, FromPopup);
        ToSelector.PickCommand = Closing(dialog.PickToCommand, ToPopup);

        // The overlay may reuse this view for the busy dialog that follows the confirmed one (same type): no Loaded then.
        if (dialog.IsBusy && IsLoaded)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, FocusInitial);
        }
    }

    private static RelayCommand<DateOnly> Closing(IRelayCommand<DateOnly> pick, Popup popup) =>
        new(date =>
        {
            pick.Execute(date);
            popup.IsOpen = false;
        });

    // Esc cancels the dialog; a first Esc with a date popup open closes only the popup (PopupKeyboard marks that key handled
    // inside the popup, and an open popup is closed here when the key comes from outside it).
    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not ExportDialogViewModel dialog || e.Handled || Keyboard.Modifiers != ModifierKeys.None)
        {
            return;
        }

        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            if (FromPopup.IsOpen || ToPopup.IsOpen)
            {
                FromPopup.IsOpen = false;
                ToPopup.IsOpen = false;
                return;
            }

            dialog.CancelCommand.Execute(null);
        }
    }
}
