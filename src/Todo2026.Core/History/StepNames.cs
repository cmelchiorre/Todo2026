namespace Todo2026.Core.History;

// How a session-history step names an ITEM or a TAG: one rule everywhere (ui-ux-specs §2.1).
internal static class StepNames
{
    private const int NameLimit = 40;

    // 'Title' for step descriptions.
    public static string Quote(string name) => "'" + Shorten(name) + "'";

    // A name longer than 40 characters is cut to 39 plus an ellipsis (P2-07).
    public static string Shorten(string name) => name.Length > NameLimit ? name[..(NameLimit - 1)] + "…" : name;
}
