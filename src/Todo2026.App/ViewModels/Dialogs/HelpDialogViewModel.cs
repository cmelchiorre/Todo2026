using CommunityToolkit.Mvvm.Input;

namespace Todo2026.App.ViewModels.Dialogs;

// One line of the help: what a command does and the keys that run it.
public sealed record HelpEntry(string Description, string Keys);

// A titled group of help lines.
public sealed record HelpSection(string Heading, IReadOnlyList<HelpEntry> Entries);

// The Help dialog (ShowHelp, Ctrl+H): the commands and keyboard shortcuts of the page it was opened from. Informational only, so
// Close, Esc and every dismissal complete it the same way.
public sealed partial class HelpDialogViewModel(string heading, IReadOnlyList<HelpSection> sections) : DialogViewModel<bool>
{
    public string Heading { get; } = heading;

    public IReadOnlyList<HelpSection> Sections { get; } = sections;

    [RelayCommand]
    private void Close() => Complete(true);
}
