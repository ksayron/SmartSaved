using Microsoft.AspNetCore.Mvc;
using PKB.Application.DTOs;
using PKB.Application.Interfaces;
using PKB.Domain.Enums;

namespace PKB.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ItemsController : ControllerBase
{
    private readonly IKnowledgeItemService _itemService;

    public ItemsController(IKnowledgeItemService itemService)
    {
        _itemService = itemService;
    }

    private Guid GetUserId()
    {
        if (HttpContext.Items.TryGetValue("UserId", out var userId) && userId is Guid id)
            return id;
        throw new UnauthorizedAccessException("User not resolved. Provide X-User-TelegramId header.");
    }

    [HttpPost]
    public async Task<ActionResult<CreateItemResult>> Create([FromBody] CreateItemRequest request, CancellationToken ct)
    {
        var userId = GetUserId();
        var result = await _itemService.CreateItemAsync(userId, request, ct);

        if (result.IsDuplicate)
            return Ok(result); // 200 with duplicate info, not 201

        return CreatedAtAction(nameof(GetById), new { id = result.Item.Id }, result);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ItemResponse>>> GetAll(
        [FromQuery] ReadingStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var userId = GetUserId();
        var items = await _itemService.GetItemsAsync(userId, status, page, pageSize, ct);
        return Ok(items);
    }

    [HttpGet("number/{number:int}")]
    public async Task<ActionResult<ItemResponse>> GetByNumber(int number, CancellationToken ct)
    {
        var userId = GetUserId();
        var item = await _itemService.GetItemByNumberAsync(userId, number, ct);
        if (item is null) return NotFound();
        return Ok(item);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ItemResponse>> GetById(Guid id, CancellationToken ct)
    {
        var item = await _itemService.GetItemAsync(id, ct);
        if (item is null) return NotFound();
        return Ok(item);
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<ItemResponse>> UpdateStatus(
        Guid id, [FromBody] UpdateStatusRequest request, CancellationToken ct)
    {
        var item = await _itemService.UpdateStatusAsync(id, request.Status, ct);
        if (item is null) return NotFound();
        return Ok(item);
    }

    [HttpPost("{id:guid}/tags")]
    public async Task<ActionResult<ItemResponse>> AddTag(
        Guid id, [FromBody] AddTagRequest request, CancellationToken ct)
    {
        var item = await _itemService.AddTagAsync(id, request.TagName, ct);
        if (item is null) return NotFound();
        return Ok(item);
    }

    [HttpGet("random")]
    public async Task<ActionResult<ItemResponse>> GetRandom(CancellationToken ct)
    {
        var userId = GetUserId();
        var item = await _itemService.GetRandomItemAsync(userId, ct);
        if (item is null) return NotFound();
        return Ok(item);
    }

    [HttpGet("important")]
    public async Task<ActionResult<IReadOnlyList<ItemResponse>>> GetImportant(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var userId = GetUserId();
        var items = await _itemService.GetImportantItemsAsync(userId, page, pageSize, ct);
        return Ok(items);
    }

    [HttpPost("{id:guid}/toggle-important")]
    public async Task<ActionResult<ItemResponse>> ToggleImportant(Guid id, CancellationToken ct)
    {
        var item = await _itemService.ToggleImportantAsync(id, ct);
        if (item is null) return NotFound();
        return Ok(item);
    }

    [HttpPost("{id:guid}/delete")]
    public async Task<ActionResult<ItemResponse>> SoftDelete(Guid id, CancellationToken ct)
    {
        var item = await _itemService.SoftDeleteAsync(id, ct);
        if (item is null) return NotFound();
        return Ok(item);
    }

    [HttpPost("{id:guid}/restore")]
    public async Task<ActionResult<ItemResponse>> Restore(Guid id, CancellationToken ct)
    {
        var item = await _itemService.RestoreAsync(id, ct);
        if (item is null) return NotFound();
        return Ok(item);
    }

    [HttpGet("stats")]
    public async Task<ActionResult<StatsResponse>> GetStats(CancellationToken ct)
    {
        var userId = GetUserId();
        var stats = await _itemService.GetStatsAsync(userId, ct);
        return Ok(stats);
    }
}
