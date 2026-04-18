namespace PKB.Application.DTOs;

public class CreateItemResult
{
    public ItemResponse Item { get; set; } = null!;
    public bool IsDuplicate { get; set; }
    public ItemResponse? ExistingItem { get; set; }
}
