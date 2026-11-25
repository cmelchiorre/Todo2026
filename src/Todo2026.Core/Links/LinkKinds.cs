namespace Todo2026.Core.Links;

// What a LINK target points to, as far as its row icon is concerned (D-06).
public enum LinkKind
{
    WebPage,
    MailAddress,
    Folder,
    File,
    Email,
    Note,
    Unknown,
}

// The kind of a LINK target from its text alone (D-06, T-5-41). The disk is never consulted: the specs never verify that a
// target exists (Open LINK reports a missing target only when it is opened), and asking the file system during layout would
// make the ITEM PAGE wait on a dead UNC share or a sleeping drive. So a folder and a file are told apart by shape only: a
// trailing separator or a last segment without an extension is a folder, anything else a file. A folder whose name has a dot
// shows the file icon; that is the accepted cost of never touching the disk.
public static class LinkKinds
{
    private const string EmailPrefix = "email-";
    private const string NotePrefix = "note-";

    public static LinkKind Of(string target)
    {
        var classified = TargetClassifier.Classify(target);
        return classified.Kind switch
        {
            TargetKind.WebAddress => classified.Scheme == "mailto" ? LinkKind.MailAddress : LinkKind.WebPage,
            TargetKind.ManagedFile => ManagedKind(classified.Path),
            TargetKind.LocalPath => PathKind(classified.Path),
            _ => LinkKind.Unknown,
        };
    }

    // The application names its own files email-... and note-... (ManagedPath.FileName, D-12).
    private static LinkKind ManagedKind(string path)
    {
        var name = Path.GetFileName(path);
        if (name.StartsWith(EmailPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return LinkKind.Email;
        }

        return name.StartsWith(NotePrefix, StringComparison.OrdinalIgnoreCase) ? LinkKind.Note : PathKind(path);
    }

    private static LinkKind PathKind(string path) =>
        Path.EndsInDirectorySeparator(path) || !Path.HasExtension(path) ? LinkKind.Folder : LinkKind.File;
}
