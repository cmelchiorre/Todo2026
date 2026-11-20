using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

public enum TagEditorMode
{
    Create,
    Edit,
}

public sealed record TagEditorResult(string Name, string Color);

public sealed class TagSwatchViewModel(string hex)
{
    public string Hex { get; } = hex;

    public bool IsChecked { get; set; }
}

// Compile-only stub of the RED step: the behavior arrives with the GREEN step.
public sealed class TagEditorDialogViewModel : DialogViewModel<TagEditorResult>
{
    private readonly string _blank = "";

    public TagEditorDialogViewModel(
        TagEditorMode mode,
        string initialName,
        string initialColor,
        IReadOnlyList<string> palette,
        Func<string, string?> findOtherTag)
    {
    }

    public string Heading => _blank;

    public string ConfirmLabel => _blank;

    public string Name { get; set; } = "";

    public string Hex { get; set; } = "";

    public ObservableCollection<TagSwatchViewModel> Swatches { get; } = [];

    public string Message => _blank;

    public bool HasMessage => _blank.Length > 0;

    public IRelayCommand ConfirmCommand { get; } = new RelayCommand(() => { });

    public IRelayCommand<string> SelectSwatchCommand { get; } = new RelayCommand<string>(_ => { });
}
