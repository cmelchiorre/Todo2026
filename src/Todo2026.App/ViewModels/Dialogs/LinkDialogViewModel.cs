using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// The result of the link dialog: the caption and the target, trimmed at both ends and verbatim inside. A null dialog result
// means Cancel (Edit ITEM Contents 3b).
public sealed record LinkResult(string Caption, string Target);

// The link dialog of Edit ITEM Contents 3, 3a, 3b (P4-09): a caption and a target, prefilled from the selection or from the
// embedded link being edited. The dialog is the only validation point (Edit ITEM Contents, Additional Information): both texts
// are mandatory and the target must be a file path or a URL. The editor trusts a confirmed result and puts it in the document.
public sealed partial class LinkDialogViewModel : DialogViewModel<LinkResult>
{
    private const string BothRequired = "Enter a caption and a target.";
    private const string PathOrUrl = "Enter a file path or a URL.";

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

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    [NotifyPropertyChangedFor(nameof(Message))]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string Caption { get; set; } = "";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    [NotifyPropertyChangedFor(nameof(Message))]
    [NotifyPropertyChangedFor(nameof(HasMessage))]
    public partial string Target { get; set; } = "";

    // Why the confirmation is not available, or nothing while it is. Shown from the start: a new link opens with an empty target.
    public string Message
    {
        get
        {
            if (Caption.Trim().Length == 0 || Target.Trim().Length == 0)
            {
                return BothRequired;
            }

            // A path with spaces, a relative path, a UNC path and a URL all pass: the framework's own parser is the one rule.
            return Uri.TryCreate(Target.Trim(), UriKind.RelativeOrAbsolute, out _) ? "" : PathOrUrl;
        }
    }

    public bool HasMessage => Message.Length > 0;

    private bool CanConfirm() => !HasMessage;

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        // Enter in a field runs this directly: a disabled confirmation completes nothing.
        if (!CanConfirm())
        {
            return;
        }

        Complete(new LinkResult(Caption.Trim(), Target.Trim()));
    }
}
