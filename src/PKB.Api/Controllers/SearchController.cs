using Microsoft.AspNetCore.Mvc;
using PKB.Application.DTOs;
using PKB.Application.Interfaces;

namespace PKB.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly ISearchService _searchService;

    public SearchController(ISearchService searchService)
    {
        _searchService = searchService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SearchResultResponse>>> Search(
        [FromQuery] string q, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest("Query parameter 'q' is required.");

        if (!HttpContext.Items.TryGetValue("UserId", out var userIdObj) || userIdObj is not Guid userId)
            return Unauthorized();

        var results = await _searchService.SearchAsync(userId, q, ct);
        return Ok(results);
    }
}
