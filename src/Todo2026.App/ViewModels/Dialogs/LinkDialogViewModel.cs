using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

public sealed record LinkResult(string Caption, string Target);

// RED skeleton: compiles, does nothing.
public sealed partial class LinkDialogViewModel : DialogViewModel<LinkResult>
{
    public LinkDialogViewModel(LinkContext context)
    {
    }

    public string Heading { get; } = "Link";

    [ObservableProperty]
    public partial string Caption { get; set; } = "";

    [ObservableProperty]
    public partial string Target { get; set; } = "";

    [RelayCommand]
    private void Confirm() => _ = Caption;
}
