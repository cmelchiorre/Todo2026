namespace Todo2026.Core.Domain;

// TAG (entity-model §2.2). Names are unique ignoring case and surrounding whitespace (NameKey).
public sealed class Tag
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public string NameKey { get; set; } = "";

    public string Color { get; set; } = "";

    public static string KeyOf(string name) => name.Trim().ToLowerInvariant();

    // A copy for history snapshots: the store and the session history never share one instance.
    public Tag Clone() => new()
    {
        Id = Id,
        Name = Name,
        NameKey = NameKey,
        Color = Color,
    };

    public static Tag Create(string name, string color) => new()
    {
        Id = Guid.CreateVersion7(),
        Name = name,
        NameKey = KeyOf(name),
        Color = color,
    };
}
