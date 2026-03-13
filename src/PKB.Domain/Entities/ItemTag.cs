namespace PKB.Domain.Entities;

public class ItemTag
{
    public Guid ItemId { get; private set; }
    public Guid TagId { get; private set; }

    public KnowledgeItem Item { get; private set; } = null!;
    public Tag Tag { get; private set; } = null!;

    private ItemTag() { }

    public ItemTag(Guid itemId, Guid tagId)
    {
        ItemId = itemId;
        TagId = tagId;
    }
}
