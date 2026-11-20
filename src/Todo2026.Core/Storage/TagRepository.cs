using LiteDB;
using Todo2026.Core.Domain;

namespace Todo2026.Core.Storage;

public sealed class TagRepository(LiteDatabase database)
{
    private ILiteCollection<Tag> Tags => database.GetCollection<Tag>(StoreCollections.Tags);

    // The unique NameKey index (StoreFile.InitializeNew) rejects a name that matches an existing one ignoring case and spaces.
    public void Insert(Tag tag)
    {
        tag.NameKey = Tag.KeyOf(tag.Name);
        Tags.Insert(tag);
    }

    public Tag? FindById(Guid id) => Tags.FindById(id);

    // Re-derives NameKey, so a rename can never leave a stale key behind; false when the TAG is gone.
    public bool Update(Tag tag)
    {
        tag.NameKey = Tag.KeyOf(tag.Name);
        return Tags.Update(tag);
    }

    // Named Remove, not Delete: only the ITEM deletion path may be called Delete (ArchitectureTests).
    public bool Remove(Guid id) => Tags.Delete(id);

    public IReadOnlyList<Tag> GetAll() => Tags.FindAll().ToList();

    public Tag? FindByName(string name)
    {
        var key = Tag.KeyOf(name);
        return Tags.FindOne(tag => tag.NameKey == key);
    }
}
