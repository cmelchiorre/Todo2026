using LiteDB;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Storage;

// The single document of collection backlog_order: the ordered ITEM ids of the BACKLOG (DC-06).
public sealed class BacklogOrder
{
    public int Id { get; set; } = 1;

    public List<Guid> ItemIds { get; set; } = [];
}

public sealed class BacklogRepository(LiteDatabase database)
{
    private const int OrderingDocumentId = 1;

    // Never inserts: an empty store has no ordering document until the first save.
    public IReadOnlyList<Guid> GetCurrentOrdering()
    {
        var collection = database.GetCollection<BacklogOrder>(StoreCollections.BacklogOrder);
        return collection.FindById(OrderingDocumentId)?.ItemIds ?? [];
    }

    public void SaveCurrentOrdering(IReadOnlyList<Guid> itemIds)
    {
        var collection = database.GetCollection<BacklogOrder>(StoreCollections.BacklogOrder);
        collection.Upsert(new BacklogOrder { Id = OrderingDocumentId, ItemIds = [.. itemIds] });
    }

    // The BACKLOG: OPEN and SCHEDULED ITEMs in the stored ordering. Ids without such an ITEM are skipped.
    // ITEMs missing from the ordering are appended by CreatedDate then Id, in memory only: this never writes.
    public IReadOnlyList<Item> GetOrderedBacklog()
    {
        var open = database.GetCollection<Item>(StoreCollections.Items)
            .FindAll()
            .Where(item => item.Status is ItemStatus.Open or ItemStatus.Scheduled)
            .ToList();

        var byId = open.ToDictionary(item => item.Id);
        var placed = new HashSet<Guid>();
        var ordered = new List<Item>();
        foreach (var id in GetCurrentOrdering())
        {
            if (byId.TryGetValue(id, out var item) && placed.Add(id))
            {
                ordered.Add(item);
            }
        }

        ordered.AddRange(open
            .Where(item => !placed.Contains(item.Id))
            .OrderBy(item => item.CreatedDate)
            .ThenBy(item => item.Id));

        return ordered;
    }
}
