using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// RED skeleton (plan 05-17 Task 1).
public enum RemoveLinkChoice
{
    Cancel,
    RemoveOnly,
    DeleteFile,
}

public sealed partial class RemoveLinkDialogViewModel(string caption, string fileName) : DialogViewModel<RemoveLinkChoice>
{
    public string Caption { get; } = caption;

    public string FileName { get; } = fileName;

    public string Heading { get; } = "";

    public string Message { get; } = "";

    [RelayCommand]
    private void RemoveOnly() => Complete(RemoveLinkChoice.Cancel);

    [RelayCommand]
    private void DeleteFile() => Complete(RemoveLinkChoice.Cancel);
}
