using Microsoft.AspNetCore.Mvc;
using PKB.Application.DTOs;
using PKB.Application.Interfaces;

namespace PKB.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AnalyticsController : ControllerBase
{
    private readonly IDigestService _digestService;

    public AnalyticsController(IDigestService digestService)
    {
        _digestService = digestService;
    }

    [HttpGet("digest")]
    public async Task<ActionResult<DigestResponse>> GetDigest(CancellationToken ct)
    {
        if (!HttpContext.Items.TryGetValue("UserId", out var userIdObj) || userIdObj is not Guid userId)
            return Unauthorized();

        var digest = await _digestService.GenerateDigestAsync(userId, ct);
        return Ok(digest);
    }
}
