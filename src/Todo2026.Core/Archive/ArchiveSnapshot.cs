using Todo2026.Core.Domain;

namespace Todo2026.Core.Archive;

// The whole state a Reopen ITEM step moves between (D-15): the ITEM (a deep clone), the full resolved BACKLOG ordering, and the
// TAGs the Reopen re-created (clones, with their ids and colors, so a Redo creates them again exactly). The BacklogSnapshot shape
// plus CreatedTags: the Undo removes those TAGs again.
public sealed record ArchiveSnapshot(Item Item, IReadOnlyList<Guid> Ordering, IReadOnlyList<Tag> CreatedTags);
