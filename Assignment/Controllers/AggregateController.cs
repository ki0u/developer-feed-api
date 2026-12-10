using Assignment.Models;
using Assignment.Services;
using Microsoft.AspNetCore.Mvc;

namespace Assignment.Controllers;

[ApiController]
[Route("api/aggregate")]
public sealed class AggregateController(FeedAggregator aggregator) : ControllerBase
{
    /// <summary>
    /// fetches all sources together, then filters and sorts the combined results.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<AggregatedDataResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<AggregatedDataResponse>(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AggregatedDataResponse>> Get(
        CancellationToken cancellationToken, string? category = null, string sort = "newest")
    {
        var oldestFirst = string.Equals(sort, "oldest", StringComparison.OrdinalIgnoreCase);
        if (!oldestFirst && !string.Equals(sort, "newest", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(sort), "Use newest or oldest.");
            return ValidationProblem(ModelState);
        }

        var response = await aggregator.GetAsync(category, oldestFirst, cancellationToken);
        return response.Sources.Values.Any(status => status is "available" or "cached" or "stale")
            ? Ok(response)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, response);
    }
}
