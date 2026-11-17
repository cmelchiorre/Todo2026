using CommunityToolkit.Mvvm.Input;
using Todo2026.Core.Backlog;

namespace Todo2026.App.ViewModels.Dialogs;

// Cancel is the first member on purpose: default(UnsavedChangesChoice), Esc and every dismissal mean Cancel, so no key or
// dismissal can drop a draft by accident (D-05, Close ITEM PAGE 2b.4).
public enum UnsavedChangesChoice
{
    Cancel,
    Save,
    Discard,
}

// The unsaved-changes dialog of Close ITEM PAGE (2b): Save, Discard or Cancel. With a blank Title Save is disabled and
// the dialog states why (D-01, 2b.1); Discard and Cancel stay available.
public sealed partial class UnsavedChangesDialogViewModel(bool isTitleValid) : DialogViewModel<UnsavedChangesChoice>
{
    public string Heading { get; } = "Unsaved changes";

    public string Message { get; } = "Save your changes before closing?";

    public bool IsTitleRequiredVisible => !isTitleValid;

    public string TitleRequiredMessage { get; } = ItemDraft.TitleRequiredMessage;

    public bool IsSaveAvailable => isTitleValid;

    [RelayCommand(CanExecute = nameof(IsSaveAvailable))]
    private void Save()
    {
        // The command is disabled with a blank Title; a direct Execute must not complete with Save either.
        if (isTitleValid)
        {
            Complete(UnsavedChangesChoice.Save);
        }
    }

    [RelayCommand]
    private void Discard() => Complete(UnsavedChangesChoice.Discard);
}
