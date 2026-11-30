using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace Todo2026.App.Services;

// The Windows folder and Save As dialogs behind a seam (arch 1.3, the ITargetLauncher pattern): tests use a fake, so no test
// ever opens a dialog. Both return the chosen path, or null when the USER cancels.
public interface IFileDialogs
{
    string? PickFolder(string? initialFolder, string title);

    string? SaveAs(string filter, string defaultExtension, string fileName, string? initialFolder);
}

// The real dialogs, owned by the main window. An initial folder that does not exist is not passed on: the dialog then opens
// where Windows decides.
public sealed class WindowsFileDialogs : IFileDialogs
{
    public string? PickFolder(string? initialFolder, string title)
    {
        var dialog = new OpenFolderDialog
        {
            Title = title,
            Multiselect = false,
        };
        if (ExistingFolder(initialFolder) is { } folder)
        {
            dialog.InitialDirectory = folder;
        }

        return dialog.ShowDialog(Application.Current?.MainWindow) == true ? dialog.FolderName : null;
    }

    public string? SaveAs(string filter, string defaultExtension, string fileName, string? initialFolder)
    {
        var dialog = new SaveFileDialog
        {
            Filter = filter,
            DefaultExt = defaultExtension,
            AddExtension = true,
            FileName = fileName,
            OverwritePrompt = true,
        };
        if (ExistingFolder(initialFolder) is { } folder)
        {
            dialog.InitialDirectory = folder;
        }

        return dialog.ShowDialog(Application.Current?.MainWindow) == true ? dialog.FileName : null;
    }

    private static string? ExistingFolder(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            return null;
        }

        try
        {
            return Directory.Exists(folder) ? Path.GetFullPath(folder) : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException or System.Security.SecurityException)
        {
            return null;
        }
    }
}
