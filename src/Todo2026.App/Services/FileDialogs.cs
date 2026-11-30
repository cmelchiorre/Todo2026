namespace Todo2026.App.Services;

// RED skeleton: the seam only.
public interface IFileDialogs
{
    string? PickFolder(string? initialFolder, string title);

    string? SaveAs(string filter, string defaultExtension, string fileName, string? initialFolder);
}
