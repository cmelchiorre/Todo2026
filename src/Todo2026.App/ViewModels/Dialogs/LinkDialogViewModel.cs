using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// The result of the link dialog: the caption and the target, trimmed at both ends and verbatim inside. A null dialog result
// means Cancel (Edit ITEM Contents 3b).
public sealed record LinkResult(string Caption, string Target);

// The link dialog of Edit ITEM Contents 3, 3a, 3b (P4-09): a caption and a target, prefilled from the selection or from the
// embedded link being edited. The dialog only collects the two texts; the editor puts them in the document.
public sealed partial class LinkDialogViewModel : DialogViewModel<LinkResult>
{
    public LinkDialogViewModel(LinkContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        IsExisting = context.IsExisting;
        Heading = context.IsExisting ? "Edit link" : "Link";
        Caption = context.Caption;
        Target = context.Target;
        FocusTargetFirst = context.Caption.Length > 0;
    }

    public bool IsExisting { get; }

    public string Heading { get; }

    public string ConfirmLabel { get; } = "Set link";

    public string CaptionPrompt { get; } = "Caption";

    public string TargetPrompt { get; } = "File path or URL";

    // The target field takes the first focus when the caption is already there (a selection or an existing link).
    public bool FocusTargetFirst { get; }

    // Why the confirmation is not available; the validation rules arrive with the next task.
    public string Message { get; } = "";

    public bool HasMessage => Message.Length > 0;

    [ObservableProperty]
    public partial string Caption { get; set; } = "";

    [ObservableProperty]
    public partial string Target { get; set; } = "";

    [RelayCommand]
    private void Confirm() => Complete(new LinkResult(Caption.Trim(), Target.Trim()));
}
