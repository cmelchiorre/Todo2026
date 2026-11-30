using Todo2026.Core.Domain;
using Todo2026.Core.History;
using Todo2026.Core.Storage;

namespace Todo2026.Core.Archive;

// Owns the ARCHIVE: the read of the ARCHIVED ITEMs in ARCHIVE order (Show ARCHIVE PAGE). Later plans of Phase 6 add Reopen,
// the date ranges and the deletion after an export to this class; their writes run inside one DataStore.InTransaction and
// push one snapshot step on the session history, the BacklogService pattern.
public sealed class ArchiveService(
    DataStore data,
    ItemRepository items,
    BacklogRepository backlog,
    TagRepository tags,
    ChangeHistory history,
    TimeProvider time,
    Random? random = null)
{
    // The write side of the ARCHIVE (Reopen, the deletion after an export) uses these; the read below needs only the ITEMs.
    private readonly DataStore _data = data;
    private readonly BacklogRepository _backlog = backlog;
    private readonly TagRepository _tags = tags;
    private readonly ChangeHistory _history = history;
    private readonly Random _random = random ?? Random.Shared;

    public DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    // Show ARCHIVE PAGE (ARCH-01, D-06): every ARCHIVED ITEM in ARCHIVE order, read in one query. The ITEMs are copies, so a
    // caller can never change the store through them. Reads only; nothing is written.
    public IReadOnlyList<Item> GetArchive() =>
        ArchiveOrdering.Order(items.GetAll().Where(item => item.Status == ItemStatus.Archived).Select(item => item.Clone()));

    // RED stubs (plan 06-06 Task 1): replaced by the implementation.
    public IReadOnlyList<string> MissingTagsOf(Guid id) => _random is null ? [id.ToString()] : [];

    public void Reopen(Guid id) => _ = _random.Equals(id);
}
