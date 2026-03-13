namespace PKB.Domain.Entities;

public class Tag
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;

    public ICollection<ItemTag> ItemTags { get; private set; } = new List<ItemTag>();

    private Tag() { }

    public Tag(string name)
    {
        Id = Guid.NewGuid();
        Name = name.ToLowerInvariant().Trim();
    }
}
