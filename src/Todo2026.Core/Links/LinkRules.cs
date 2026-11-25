namespace Todo2026.Core.Links;

// The caption and target rules of a LINK and of an embedded link (Add LINK (Manual), Edit LINK, Edit ITEM Contents 3; D-02,
// D-14). The message constants are the single source of the link dialog texts.
public static class LinkRules
{
    public const string BothRequired = "Enter a caption and a target.";
    public const string CaptionRequired = "Enter a caption.";
    public const string TargetRequired = "Enter a target.";
    public const string TargetHint = "Enter a file path or an http, https or mailto address.";

    // Null when the caption can be saved. Only blank text is refused: the stored text stays verbatim (D-02).
    public static string? CaptionError(string? caption) => string.IsNullOrWhiteSpace(caption) ? CaptionRequired : null;

    // Null when the target can be saved. Only blank text is refused: what may be opened is decided again at open time (D-01),
    // which is the authoritative check for a stored target.
    public static string? TargetError(string? target) => string.IsNullOrWhiteSpace(target) ? TargetRequired : null;

    // Why the dialog cannot be confirmed, or "" while it can. A read-only target (an email copy being added, D-14) is not
    // validated: only the caption is editable.
    public static string DialogMessage(string caption, string target, bool targetReadOnly)
    {
        if (targetReadOnly)
        {
            return CaptionError(caption) is null ? "" : CaptionRequired;
        }

        if (CaptionError(caption) is not null || TargetError(target) is not null)
        {
            return BothRequired;
        }

        return TargetClassifier.IsAcceptable(target) ? "" : TargetHint;
    }
}
