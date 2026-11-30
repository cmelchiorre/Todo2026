using Todo2026.App.Services;

namespace Todo2026.Tests.Support;

// The file dialogs as tests see them: no window ever opens. Each answer is scripted (null = the USER cancelled), and every call
// is recorded in order.
internal sealed class FakeFileDialogs : IFileDialogs
{
    private readonly List<FolderPick> _folderPicks = [];
    private readonly List<SaveAsRequest> _saveAsRequests = [];

    public string? FolderAnswer { get; set; }

    public string? SaveAsAnswer { get; set; }

    public IReadOnlyList<FolderPick> FolderPicks => _folderPicks;

    public IReadOnlyList<SaveAsRequest> SaveAsRequests => _saveAsRequests;

    public string? PickFolder(string? initialFolder, string title)
    {
        _folderPicks.Add(new FolderPick(initialFolder, title));
        return FolderAnswer;
    }

    public string? SaveAs(string filter, string defaultExtension, string fileName, string? initialFolder)
    {
        _saveAsRequests.Add(new SaveAsRequest(filter, defaultExtension, fileName, initialFolder));
        return SaveAsAnswer;
    }

    internal sealed record FolderPick(string? InitialFolder, string Title);

    internal sealed record SaveAsRequest(string Filter, string DefaultExtension, string FileName, string? InitialFolder);
}
