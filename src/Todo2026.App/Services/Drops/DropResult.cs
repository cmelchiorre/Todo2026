using Todo2026.App.Services.Email;

namespace Todo2026.App.Services.Drops;

// What one drop on the Links control is (Add LINK to ITEM (Drag and Drop); ITEM-12, ITEM-13, INTEG-02, D-09). A LocalItem is one
// file or folder of the standard Windows file drop, a Url one web address with the title the drag source supplied (never fetched),
// an Email one dragged message read into memory, and Rejected a drop the page refuses with a notice.
public abstract record DropResult
{
    private DropResult()
    {
    }

    // One file or folder: the absolute path (normalised by Path.GetFullPath). Whether it is a folder is not asked of the disk at a
    // drop (D-30, Phase 5 IN-03); the LINK kind is decided by the text (LinkKinds).
    public sealed record LocalItem(string FullPath) : DropResult;

    // One http, https or mailto address as the drag source provided it, and the page title when the source supplied one.
    public sealed record Url(string Address, string? Title) : DropResult;

    // One dragged email (a virtual .msg or .eml file, or a mail client's temporary .eml/.msg file, D-21): the name the source gave
    // it and its bytes, held in memory until the link dialog is confirmed or cancelled (D-22). Nothing is written at the drop.
    public sealed record Email(string Name, byte[] Bytes, EmailFormat Format) : DropResult;

    // A drop that cannot become a LINK: several items, or an item that is not a file, folder, URL or email.
    public sealed record Rejected(DropRejection Reason) : DropResult;
}

// NotSingle and Unsupported show the D-09 notice; EmailUnreadable and TooLarge are a dragged email that cannot be read (flow 5a:
// "The email could not be added").
public enum DropRejection
{
    NotSingle,
    Unsupported,
    EmailUnreadable,
    TooLarge,
}

// What a drag over the Links control would do (D-10, D-18): Nothing for data with none of the known formats (no drop), Rejectable
// for a recognisable drag that the drop will refuse with the notice (Copy without highlight, so Drop still fires), Acceptable for
// one item that becomes a LINK (Copy with the accent highlight).
public enum DropCheck
{
    Nothing,
    Rejectable,
    Acceptable,
}
