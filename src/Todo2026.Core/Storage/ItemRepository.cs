using LiteDB;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Storage;

public sealed class ItemRepository(LiteDatabase database)
{
    private ILiteCollection<Item> Items => database.GetCollection<Item>(StoreCollections.Items);

    public void Insert(Item item) => Items.Insert(item);

    public bool Update(Item item) => Items.Update(item);

    public bool Delete(Guid id) => Items.Delete(id);

    public Item? FindById(Guid id) => Items.FindById(id);

    public IReadOnlyList<Item> GetAll() => Items.FindAll().ToList();
}
