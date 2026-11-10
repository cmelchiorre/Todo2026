using LiteDB;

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
}
