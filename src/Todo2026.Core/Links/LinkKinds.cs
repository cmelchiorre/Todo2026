namespace Todo2026.Core.Links;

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

// RED skeleton: the heuristic follows in the GREEN commit of plan 05-15.
public static class LinkKinds
{
    public static LinkKind Of(string target) => LinkKind.Unknown;
}
