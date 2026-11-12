using Todo2026.Core.Domain;

namespace Todo2026.Core.Backlog;

// One ITEM inside a history snapshot: State null means the ITEM does not exist in that state.
public sealed record ItemChange(Guid Id, Item? State);

// The whole state a BACKLOG change can touch: the affected ITEMs (deep clones) and the full resolved ordering.
public sealed record BacklogSnapshot(IReadOnlyList<ItemChange> Items, IReadOnlyList<Guid> Ordering);
